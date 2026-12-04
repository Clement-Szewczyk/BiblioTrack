using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BiblioTrack.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGoogleBooksId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Books_BnfArkId",
                table: "Books");

            migrationBuilder.AlterColumn<string>(
                name: "BnfArkId",
                table: "Books",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "GoogleBooksId",
                table: "Books",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Books_BnfArkId",
                table: "Books",
                column: "BnfArkId",
                unique: true,
                filter: "[BnfArkId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Books_GoogleBooksId",
                table: "Books",
                column: "GoogleBooksId",
                unique: true,
                filter: "[GoogleBooksId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM Books WHERE GoogleBooksId IS NOT NULL)
                    THROW 51000, 'Cannot remove Google Books IDs while Google Books records exist.', 1;
                """);

            migrationBuilder.DropIndex(
                name: "IX_Books_BnfArkId",
                table: "Books");

            migrationBuilder.DropIndex(
                name: "IX_Books_GoogleBooksId",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "GoogleBooksId",
                table: "Books");

            migrationBuilder.AlterColumn<string>(
                name: "BnfArkId",
                table: "Books",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Books_BnfArkId",
                table: "Books",
                column: "BnfArkId",
                unique: true);
        }
    }
}
