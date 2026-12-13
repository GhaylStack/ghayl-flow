using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylFlow.Migrations.PostgreSQL.Workflows;

/// <inheritdoc />
public partial class FlowCorrectionsAndDeadlines : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "NextNoticeAt",
            schema: "workflows",
            table: "Requests",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PriorPurchase",
            schema: "workflows",
            table: "Decisions",
            type: "text",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Requests_TenantId_NextNoticeAt",
            schema: "workflows",
            table: "Requests",
            columns: new[] { "TenantId", "NextNoticeAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Requests_TenantId_NextNoticeAt",
            schema: "workflows",
            table: "Requests");

        migrationBuilder.DropColumn(
            name: "NextNoticeAt",
            schema: "workflows",
            table: "Requests");

        migrationBuilder.DropColumn(
            name: "PriorPurchase",
            schema: "workflows",
            table: "Decisions");
    }
}
