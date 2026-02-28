using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLiBanLinhKien.Migrations
{
    /// <inheritdoc />
    public partial class AddKhachDuaToHoaDon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "KhachDua",
                table: "HoaDon",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KhachDua",
                table: "HoaDon");
        }
    }
}
