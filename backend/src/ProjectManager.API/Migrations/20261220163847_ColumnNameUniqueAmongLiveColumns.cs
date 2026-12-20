using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectManager.API.Migrations
{
    /// <inheritdoc />
    public partial class ColumnNameUniqueAmongLiveColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ColumnDefinitions_BoardId_Name",
                table: "ColumnDefinitions");

            migrationBuilder.CreateIndex(
                name: "IX_ColumnDefinitions_BoardId_Name",
                table: "ColumnDefinitions",
                columns: new[] { "BoardId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ColumnDefinitions_BoardId_Name",
                table: "ColumnDefinitions");

            migrationBuilder.CreateIndex(
                name: "IX_ColumnDefinitions_BoardId_Name",
                table: "ColumnDefinitions",
                columns: new[] { "BoardId", "Name" },
                unique: true);
        }
    }
}
