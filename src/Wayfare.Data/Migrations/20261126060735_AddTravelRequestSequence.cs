using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wayfare.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTravelRequestSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PolicyViolationDetails",
                table: "TravelRequests",
                newName: "ViolationNotes");

            migrationBuilder.RenameColumn(
                name: "FlightClass",
                table: "ItinerarySegments",
                newName: "TravelClass");

            migrationBuilder.CreateSequence(
                name: "TravelRequestNumbers");

            migrationBuilder.AlterColumn<decimal>(
                name: "EstimatedCost",
                table: "ItinerarySegments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ArrivalAt",
                table: "ItinerarySegments",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "TravelRequestNumbers");

            migrationBuilder.RenameColumn(
                name: "ViolationNotes",
                table: "TravelRequests",
                newName: "PolicyViolationDetails");

            migrationBuilder.RenameColumn(
                name: "TravelClass",
                table: "ItinerarySegments",
                newName: "FlightClass");

            migrationBuilder.AlterColumn<decimal>(
                name: "EstimatedCost",
                table: "ItinerarySegments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ArrivalAt",
                table: "ItinerarySegments",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");
        }
    }
}
