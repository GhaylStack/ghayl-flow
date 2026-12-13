using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylFlow.Migrations.PostgreSQL.Workflows;

/// <inheritdoc />
public partial class ProductFlowRecords : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ClaimUntil",
            schema: "workflows",
            table: "Requests",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ClaimedBy",
            schema: "workflows",
            table: "Requests",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "FirstActor",
            schema: "workflows",
            table: "Requests",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "FirstApproval",
            schema: "workflows",
            table: "Requests",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Purchases",
            schema: "workflows",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                SubmissionKey = table.Column<Guid>(type: "uuid", nullable: false),
                RequesterId = table.Column<Guid>(type: "uuid", nullable: false),
                Amount = table.Column<decimal>(type: "numeric(15,3)", precision: 15, scale: 3, nullable: false),
                Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                Due = table.Column<DateOnly>(type: "date", nullable: false),
                CreatedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                LastModifiedBy = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Purchases", x => x.Id);
                table.ForeignKey(
                    name: "FK_Purchases_Requests_TenantId_RequestId",
                    columns: x => new { x.TenantId, x.RequestId },
                    principalSchema: "workflows",
                    principalTable: "Requests",
                    principalColumns: new[] { "TenantId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Purchases_TenantId_RequesterId_SubmissionKey",
            schema: "workflows",
            table: "Purchases",
            columns: new[] { "TenantId", "RequesterId", "SubmissionKey" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Purchases_TenantId_RequestId",
            schema: "workflows",
            table: "Purchases",
            columns: new[] { "TenantId", "RequestId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Purchases",
            schema: "workflows");

        migrationBuilder.DropColumn(
            name: "ClaimUntil",
            schema: "workflows",
            table: "Requests");

        migrationBuilder.DropColumn(
            name: "ClaimedBy",
            schema: "workflows",
            table: "Requests");

        migrationBuilder.DropColumn(
            name: "FirstActor",
            schema: "workflows",
            table: "Requests");

        migrationBuilder.DropColumn(
            name: "FirstApproval",
            schema: "workflows",
            table: "Requests");
    }
}
