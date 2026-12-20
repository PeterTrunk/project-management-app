using Microsoft.EntityFrameworkCore;
using ProjectManager.API.Common.Exceptions;
using ProjectManager.API.DTOs.Columns;
using ProjectManager.API.Model;
using ProjectManager.IntegrationTests.Infrastructure;

namespace ProjectManager.IntegrationTests.Columns
{
    /// <summary>
    /// Az új oszlop létrehozása a választott hely után: a felület két kérést küld (létrehozás a
    /// sor végére, majd átrendezés), és a második a létrehozás VÁLASZÁBÓL vett tokennel dolgozik.
    /// Ez a teszt pontosan ezt a sorrendet játssza le, külön contextekkel, ahogy két HTTP kérés.
    /// </summary>
    public class ColumnCreationTests(PostgresFixture fixture) : DatabaseTestBase(fixture)
    {
        [Fact]
        public async Task CreateThenReorder_WithTheCreateResponseToken_PutsTheColumnAfterTheChosenOne()
        {
            await using var context = CreateContext();
            var seed = await TestData.SeedProjectAsync(context, "CCR");

            await using (var arrange = CreateContext())
            {
                arrange.ColumnDefinitions.AddRange(
                    new ColumnDefinition { BoardId = seed.Board.Id, Name = "Teendo", MapsToStatus = "Todo", Position = 1 },
                    new ColumnDefinition { BoardId = seed.Board.Id, Name = "Kesz", MapsToStatus = "Done", Position = 2 });
                await arrange.SaveChangesAsync();
            }

            //A felület tárolója: a board oszlopai a létrehozás előtt (a backloggal együtt)
            List<ColumnDefinition> before;
            await using (var read = CreateContext())
            {
                before = await read.ColumnDefinitions.AsNoTracking()
                    .Where(c => c.BoardId == seed.Board.Id && !c.IsDeleted)
                    .OrderBy(c => c.Position)
                    .ToListAsync();
            }

            ColumnResponseDto created;
            await using (var createCtx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(createCtx, seed.Owner.Id);
                created = await sut.CreateColumnAsync(seed.Project.Id, seed.Board.Id, new CreateColumnDto
                {
                    Name = "Uj", MapsToStatus = "InProgress", WipLimit = null, Position = before.Count + 1
                });
            }

            //"Teendo" után: Teendo, Uj, Kesz - a backlog nincs a sorrendben, ahogy a felületen
            var todo = before.Single(c => c.Name == "Teendo");
            var done = before.Single(c => c.Name == "Kesz");
            var order = new List<ColumnOrderDto>
            {
                new() { Id = todo.Id, Position = 1, RowVersion = todo.xmin },
                new() { Id = created.Id, Position = 2, RowVersion = created.RowVersion },
                new() { Id = done.Id, Position = 3, RowVersion = done.xmin }
            };

            await using (var orderCtx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(orderCtx, seed.Owner.Id);
                await sut.OrderColumnsAsync(seed.Project.Id, seed.Board.Id, order);
            }

            await using var verify = CreateContext();
            var names = await verify.ColumnDefinitions.AsNoTracking()
                .Where(c => c.BoardId == seed.Board.Id && !c.IsDeleted && c.Position > 0)
                .OrderBy(c => c.Position)
                .Select(c => c.Name)
                .ToListAsync();

            Assert.Equal(new[] { "Teendo", "Uj", "Kesz" }, names);
        }

        /// <summary>
        /// A törlés soft delete: a sor megmarad. A név egyediségének ezért csak az ÉLŐ oszlopok
        /// között kell érvényesülnie - különben egy törölt oszlop neve örökre foglalt maradna, és
        /// az újbóli létrehozás az adatbázis egyedi indexén bukna el, belső szerverhibával.
        /// </summary>
        [Fact]
        public async Task CreateColumn_WithTheNameOfADeletedColumn_Succeeds()
        {
            await using var context = CreateContext();
            var seed = await TestData.SeedProjectAsync(context, "CDN");

            Guid firstId;
            await using (var ctx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(ctx, seed.Owner.Id);
                firstId = (await sut.CreateColumnAsync(seed.Project.Id, seed.Board.Id, new CreateColumnDto
                {
                    Name = "Teszt", MapsToStatus = "Todo", Position = 1
                })).Id;
            }

            await using (var ctx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(ctx, seed.Owner.Id);
                await sut.DeleteColumnAsync(seed.Project.Id, seed.Board.Id, firstId);
            }

            await using (var ctx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(ctx, seed.Owner.Id);
                var again = await sut.CreateColumnAsync(seed.Project.Id, seed.Board.Id, new CreateColumnDto
                {
                    Name = "Teszt", MapsToStatus = "Todo", Position = 1
                });

                Assert.NotEqual(firstId, again.Id);
            }
        }

        /// <summary>Élő oszlop nevének ismétlése kezelt hiba (400), nem belső szerverhiba.</summary>
        [Fact]
        public async Task CreateColumn_WithTheNameOfALiveColumn_IsRejectedAsValidation()
        {
            await using var context = CreateContext();
            var seed = await TestData.SeedProjectAsync(context, "CLN");

            await using (var ctx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(ctx, seed.Owner.Id);
                await sut.CreateColumnAsync(seed.Project.Id, seed.Board.Id, new CreateColumnDto
                {
                    Name = "Teszt", MapsToStatus = "Todo", Position = 1
                });
            }

            await using (var ctx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(ctx, seed.Owner.Id);
                await Assert.ThrowsAsync<ValidationException>(() =>
                    sut.CreateColumnAsync(seed.Project.Id, seed.Board.Id, new CreateColumnDto
                    {
                        Name = "Teszt", MapsToStatus = "Todo", Position = 2
                    }));
            }
        }

        /// <summary>Átnevezésnél ugyanez: másik élő oszlop neve nem vehető fel.</summary>
        [Fact]
        public async Task RenameColumn_ToTheNameOfALiveColumn_IsRejectedAsValidation()
        {
            await using var context = CreateContext();
            var seed = await TestData.SeedProjectAsync(context, "CRN");

            ColumnResponseDto second;
            await using (var ctx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(ctx, seed.Owner.Id);
                await sut.CreateColumnAsync(seed.Project.Id, seed.Board.Id, new CreateColumnDto
                {
                    Name = "Elso", MapsToStatus = "Todo", Position = 1
                });
                second = await sut.CreateColumnAsync(seed.Project.Id, seed.Board.Id, new CreateColumnDto
                {
                    Name = "Masodik", MapsToStatus = "Todo", Position = 2
                });
            }

            await using (var ctx = CreateContext())
            {
                var (sut, _) = ServiceFactory.CreateColumnService(ctx, seed.Owner.Id);
                await Assert.ThrowsAsync<ValidationException>(() =>
                    sut.UpdateColumnAsync(seed.Project.Id, seed.Board.Id, second.Id, new UpdateColumnDto
                    {
                        Name = "Elso", MapsToStatus = "Todo", WipLimit = null, RowVersion = second.RowVersion
                    }));
            }
        }
    }
}
