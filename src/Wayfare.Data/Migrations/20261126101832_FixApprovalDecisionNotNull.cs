using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wayfare.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixApprovalDecisionNotNull : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AdvancedBookingDays",
                table: "TravelPolicies",
                newName: "AdvanceBookingDays");

            // Fix any existing NULL decisions first, or the NOT NULL change (and the data) would break.
            migrationBuilder.Sql("UPDATE ApprovalSteps SET Decision = 'Pending' WHERE Decision IS NULL");

            migrationBuilder.AlterColumn<string>(
                name: "Decision",
                table: "ApprovalSteps",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Pending",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "AdvanceBookingDays",
                table: "TravelPolicies",
                newName: "AdvancedBookingDays");

            migrationBuilder.AlterColumn<string>(
                name: "Decision",
                table: "ApprovalSteps",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);
        }
    }
}
