using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecipeExtractor.Modules.Ingestion.Persistence.Migrations;

/// <inheritdoc />
internal partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ingestion_jobs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "TEXT", nullable: false),
                SourceUrl = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: false),
                Platform = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                Message = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: true),
                DocumentPath = table.Column<string>(type: "TEXT", maxLength: 1024, nullable: true),
                CreatedAt = table.Column<long>(type: "INTEGER", nullable: false),
                UpdatedAt = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ingestion_jobs", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ingestion_jobs_Status_CreatedAt",
            table: "ingestion_jobs",
            columns: new[] { "Status", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ingestion_jobs");
    }
}
