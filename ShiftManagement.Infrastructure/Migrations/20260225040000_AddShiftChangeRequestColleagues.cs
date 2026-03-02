using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShiftManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftChangeRequestColleagues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RequestedByEmployeeId",
                table: "ShiftChangeRequests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestedToEmployeeId",
                table: "ShiftChangeRequests",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_RequestedByEmployeeId",
                table: "ShiftChangeRequests",
                column: "RequestedByEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_RequestedToEmployeeId",
                table: "ShiftChangeRequests",
                column: "RequestedToEmployeeId");

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedByEmployeeId",
                table: "ShiftChangeRequests",
                column: "RequestedByEmployeeId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedToEmployeeId",
                table: "ShiftChangeRequests",
                column: "RequestedToEmployeeId",
                principalTable: "Employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedByEmployeeId",
                table: "ShiftChangeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ShiftChangeRequests_Employees_RequestedToEmployeeId",
                table: "ShiftChangeRequests");

            migrationBuilder.DropIndex(
                name: "IX_ShiftChangeRequests_RequestedByEmployeeId",
                table: "ShiftChangeRequests");

            migrationBuilder.DropIndex(
                name: "IX_ShiftChangeRequests_RequestedToEmployeeId",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "RequestedByEmployeeId",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "RequestedToEmployeeId",
                table: "ShiftChangeRequests");
        }
    }
}
