using Microsoft.EntityFrameworkCore;
using ProjectManager.API.Common.Exceptions;
using ProjectManager.API.DTOs.ProjectTask;
using ProjectManager.API.Model;
using ProjectManager.IntegrationTests.Infrastructure;

namespace ProjectManager.IntegrationTests.Concurrency
{
    /// <summary>
    /// Mozgatás elavult referenciával: a kliens egy olyan feladat mögé tenné a kártyát,
    /// amelyet közben valaki egy másik oszlopba vitt. A terheléses teszt 150 egyidejű
    /// felhasználónál ebből 500-as válaszokat kapott.
    /// </summary>
    public class StaleReferenceMoveTests(PostgresFixture fixture) : DatabaseTestBase(fixture)
    {
        [Fact]
        public async Task MoveTask_ReferenceMovedToAnotherColumn_ConflictsWithoutTouchingTheColumn()
        {
            await using var context = CreateContext();
            var seed = await TestData.SeedProjectAsync(context, "STR");

            var otherColumn = new ColumnDefinition
            {
                BoardId = seed.Board.Id,
                Name = "Kész",
                MapsToStatus = "done",
                Position = 1
            };
            context.ColumnDefinitions.Add(otherColumn);
            await context.SaveChangesAsync();

            //A terheléses teszt hibás esetének alakja: a cél oszlop már újrasorszámozott
            //(1-es bucket), a referencia egy másik oszlopban a 0-s bucketben van, és a
            //pozíciórésze nagyobb. A kettő közé nem számolható pozíció, és az
            //újrasorszámozás ezen nem segít, mert a referenciát nem érinti.
            var reference = await AddTaskAsync(context, seed, otherColumn.Id, "Referencia", "0|zzzzzz");
            var moved = await AddTaskAsync(context, seed, otherColumn.Id, "Mozgatott", "0|a");
            await context.ProjectTasks
                .Where(t => t.Id == seed.Task.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.Position, "1|i00000"));

            await using var actContext = CreateContext();
            var (sut, _) = ServiceFactory.CreateTaskService(actContext, seed.Owner.Id);
            var token = (await actContext.ProjectTasks.AsNoTracking().FirstAsync(t => t.Id == moved.Id)).xmin;

            await Assert.ThrowsAsync<ConflictException>(
                () => sut.MoveTaskAsync(seed.Project.Id, moved.Id, new MoveTaskDto
                {
                    ColumnId = seed.Column.Id,
                    AfterTaskId = reference.Id,
                    RowVersion = token
                }));

            //A visszautasítás minden írás előtt történik: a cél oszlopot nem sorszámozta újra,
            //és a mozgatott feladat a helyén maradt.
            await using var verify = CreateContext();
            var targetTask = await verify.ProjectTasks.AsNoTracking().FirstAsync(t => t.Id == seed.Task.Id);
            var movedAfter = await verify.ProjectTasks.AsNoTracking().FirstAsync(t => t.Id == moved.Id);

            Assert.Equal("1|i00000", targetTask.Position);
            Assert.Equal(otherColumn.Id, movedAfter.ColumnId);
            Assert.Equal("0|a", movedAfter.Position);
        }

        private static async Task<ProjectTask> AddTaskAsync(
            DbContext ctx, SeededProject seed, Guid columnId, string title, string position)
        {
            var task = new ProjectTask
            {
                ProjectId = seed.Project.Id,
                BoardId = seed.Board.Id,
                ColumnId = columnId,
                TaskKey = $"{seed.Project.ProjKey}-{Guid.NewGuid().ToString()[..6]}",
                Title = title,
                Position = position,
                CreatedById = seed.Owner.Id
            };

            ctx.Add(task);
            await ctx.SaveChangesAsync();
            return task;
        }
    }
}
