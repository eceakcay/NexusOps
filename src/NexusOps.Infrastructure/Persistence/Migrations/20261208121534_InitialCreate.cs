using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusOps.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261208121534_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Devices",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                Location = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Devices", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Alerts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                DeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                Severity = table.Column<int>(type: "integer", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                AcknowledgedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Alerts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Alerts_Devices_DeviceId",
                    column: x => x.DeviceId,
                    principalTable: "Devices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "TelemetryRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                DeviceId = table.Column<Guid>(type: "uuid", nullable: false),
                MetricType = table.Column<int>(type: "integer", nullable: false),
                Value = table.Column<double>(type: "double precision", nullable: false),
                Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TelemetryRecords", x => x.Id);
                table.ForeignKey(
                    name: "FK_TelemetryRecords_Devices_DeviceId",
                    column: x => x.DeviceId,
                    principalTable: "Devices",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Alerts_CreatedAt",
            table: "Alerts",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Alerts_DeviceId",
            table: "Alerts",
            column: "DeviceId");

        migrationBuilder.CreateIndex(
            name: "IX_Alerts_Severity",
            table: "Alerts",
            column: "Severity");

        migrationBuilder.CreateIndex(
            name: "IX_Alerts_Status",
            table: "Alerts",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Devices_Status",
            table: "Devices",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Devices_Type",
            table: "Devices",
            column: "Type");

        migrationBuilder.CreateIndex(
            name: "IX_TelemetryRecords_DeviceId_MetricType_Timestamp",
            table: "TelemetryRecords",
            columns: new[] { "DeviceId", "MetricType", "Timestamp" });

        migrationBuilder.CreateIndex(
            name: "IX_TelemetryRecords_DeviceId_Timestamp",
            table: "TelemetryRecords",
            columns: new[] { "DeviceId", "Timestamp" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Alerts");

        migrationBuilder.DropTable(
            name: "TelemetryRecords");

        migrationBuilder.DropTable(
            name: "Devices");
    }
}
