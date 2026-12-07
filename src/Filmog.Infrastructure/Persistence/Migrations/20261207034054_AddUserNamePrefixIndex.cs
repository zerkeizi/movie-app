using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Filmog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserNamePrefixIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_users_user_name_prefix",
                table: "users",
                column: "user_name")
                .Annotation("Npgsql:IndexOperators", new[] { "varchar_pattern_ops" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_users_user_name_prefix",
                table: "users");
        }
    }
}
