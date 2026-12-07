using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Filmog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDiaryEntriesUserFilmIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_diary_entries_user_id_film_id",
                table: "diary_entries",
                columns: new[] { "user_id", "film_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_diary_entries_user_id_film_id",
                table: "diary_entries");
        }
    }
}
