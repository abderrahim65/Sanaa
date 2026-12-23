using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SANAA.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SearchFeedbackAndAdminTelemetry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SearchQueryLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TextHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ResultCount = table.Column<int>(type: "integer", nullable: false),
                    DurationMs = table.Column<long>(type: "bigint", nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    IndexVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Succeeded = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchQueryLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SearchQueryLogs_AspNetUsers_ClientId",
                        column: x => x.ClientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "SearchFeedback",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SearchQueryLogId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsUseful = table.Column<bool>(type: "boolean", nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    IndexVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SearchFeedback", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SearchFeedback_AspNetUsers_ClientId",
                        column: x => x.ClientId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SearchFeedback_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SearchFeedback_SearchQueryLogs_SearchQueryLogId",
                        column: x => x.SearchQueryLogId,
                        principalTable: "SearchQueryLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SearchFeedback_ClientId",
                table: "SearchFeedback",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_SearchFeedback_CreatedAt",
                table: "SearchFeedback",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SearchFeedback_ProductId",
                table: "SearchFeedback",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SearchFeedback_SearchQueryLogId_ClientId",
                table: "SearchFeedback",
                columns: new[] { "SearchQueryLogId", "ClientId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SearchQueryLogs_ClientId",
                table: "SearchQueryLogs",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_SearchQueryLogs_CreatedAt",
                table: "SearchQueryLogs",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SearchFeedback");

            migrationBuilder.DropTable(
                name: "SearchQueryLogs");
        }
    }
}
