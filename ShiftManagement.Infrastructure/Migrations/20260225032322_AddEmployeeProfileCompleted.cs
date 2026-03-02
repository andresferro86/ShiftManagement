using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeProfileCompleted : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ProfileCompleted",
                table: "Employees",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProfileCompleted",
                table: "Employees");
        }
    }
}
