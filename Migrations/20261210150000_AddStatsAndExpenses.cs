using System;
using LibraryManagement.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LibraryManagement.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(BookDbContext))]
    [Migration("20261210150000_AddStatsAndExpenses")]
    public partial class AddStatsAndExpenses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "Series",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsComic",
                table: "Categories",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // Đánh dấu sẵn các thể loại truyện tranh theo tên
            migrationBuilder.Sql(
                "UPDATE \"Categories\" SET \"IsComic\" = 1 WHERE \"Name\" LIKE '%manga%' " +
                "OR \"Name\" LIKE '%truyện tranh%' OR \"Name\" LIKE '%truyen tranh%' " +
                "OR \"Name\" LIKE '%comic%' OR \"Name\" LIKE '%manhwa%' OR \"Name\" LIKE '%manhua%';");

            migrationBuilder.CreateTable(
                name: "Expenses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Amount = table.Column<long>(type: "INTEGER", nullable: false),
                    SpentAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SeriesId = table.Column<int>(type: "INTEGER", nullable: true),
                    BookId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expenses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Expenses_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Expenses_Series_SeriesId",
                        column: x => x.SeriesId,
                        principalTable: "Series",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_BookId",
                table: "Expenses",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_Expenses_SeriesId",
                table: "Expenses",
                column: "SeriesId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Expenses");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "Series");

            migrationBuilder.DropColumn(
                name: "IsComic",
                table: "Categories");
        }
    }
}
