using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRequirePasswordChangeOnNextLogin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""AspNetUsers"" ADD COLUMN IF NOT EXISTS ""RequirePasswordChangeOnNextLogin"" boolean NOT NULL DEFAULT false");

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedByEmployeeId",
                table: "ShiftChangeRequests",
                column: "RequestedByEmployeeId",
                principalTable: "Employees",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedToEmployeeId",
                table: "ShiftChangeRequests",
                column: "RequestedToEmployeeId",
                principalTable: "Employees",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""AspNetUsers"" DROP COLUMN IF EXISTS ""RequirePasswordChangeOnNextLogin""");
            migrationBuilder.DropForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedByEmployeeId",
                table: "ShiftChangeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedToEmployeeId",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "RequirePasswordChangeOnNextLogin",
                table: "AspNetUsers");
        }
    }
}
