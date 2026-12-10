using LibraryManagement.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LibraryManagement.Migrations
{
    // File gốc (tạo ngày 10/7/2026) không còn trong thư mục dự án; được viết lại
    // với đúng mã migration để khớp các database đã áp dụng nó.
    /// <inheritdoc />
    [DbContext(typeof(BookDbContext))]
    [Migration("20260710142636_AddIsDiscontinuedToSeries")]
    public partial class AddIsDiscontinuedToSeries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDiscontinued",
                table: "Series",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDiscontinued",
                table: "Series");
        }
    }
}
