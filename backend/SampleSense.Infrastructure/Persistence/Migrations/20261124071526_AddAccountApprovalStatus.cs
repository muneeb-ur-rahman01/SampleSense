using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SampleSense.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountApprovalStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccountStatus",
                table: "AspNetUsers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Approved");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AspNetUsers_AccountStatus",
                table: "AspNetUsers",
                sql: "[AccountStatus] IN ('Approved', 'PendingApproval', 'Rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AspNetUsers_ActiveRequiresApproval",
                table: "AspNetUsers",
                sql: "[IsActive] = 0 OR [AccountStatus] = 'Approved'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AspNetUsers_AccountStatus",
                table: "AspNetUsers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AspNetUsers_ActiveRequiresApproval",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "AccountStatus",
                table: "AspNetUsers");
        }
    }
}
