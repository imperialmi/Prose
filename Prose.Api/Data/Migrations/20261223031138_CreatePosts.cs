using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Prose.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261223031138_CreatePosts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Posts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                UpdatedOrCreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, computedColumnSql: "COALESCE(\"UpdatedAt\", \"CreatedAt\")", stored: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                Body = table.Column<JsonElement>(type: "jsonb", nullable: false),
                Slug = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Posts", x => x.Id);
                table.ForeignKey(
                    name: "FK_Posts_Accounts_AccountId",
                    column: x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Posts_AccountId",
            table: "Posts",
            column: "AccountId");

        migrationBuilder.CreateIndex(
            name: "IX_Posts_Slug",
            table: "Posts",
            column: "Slug",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Posts_UpdatedOrCreatedAt_Id",
            table: "Posts",
            columns: new[] { "UpdatedOrCreatedAt", "Id" },
            descending: new bool[0]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Posts");
    }
}
