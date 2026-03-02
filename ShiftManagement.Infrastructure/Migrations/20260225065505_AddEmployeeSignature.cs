using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeSignature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "SignatureImage",
                table: "Employees",
                type: "bytea",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SignatureImage",
                table: "Employees");
        }
    }
}
