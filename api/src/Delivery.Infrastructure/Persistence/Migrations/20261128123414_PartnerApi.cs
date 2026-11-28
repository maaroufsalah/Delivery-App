using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Delivery.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PartnerApi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "partners",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    slug = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    legacySlugs = table.Column<List<string>>(type: "text[]", nullable: false),
                    tokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    tokenPrefix = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    previousTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    isActive = table.Column<bool>(type: "boolean", nullable: false),
                    userId = table.Column<string>(type: "text", nullable: false),
                    lastCallAt = table.Column<DateTime>(type: "timestamp(3) with time zone", nullable: true),
                    createdAt = table.Column<DateTime>(type: "timestamp(3) with time zone", nullable: false),
                    updatedAt = table.Column<DateTime>(type: "timestamp(3) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_partners", x => x.id);
                    table.ForeignKey(
                        name: "FK_partners_users_userId",
                        column: x => x.userId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "partner_calls",
                columns: table => new
                {
                    id = table.Column<string>(type: "text", nullable: false),
                    partnerId = table.Column<string>(type: "text", nullable: true),
                    route = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    parcelCode = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    parcelId = table.Column<string>(type: "text", nullable: true),
                    state = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    normalized = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    legacyStatusId = table.Column<int>(type: "integer", nullable: true),
                    fromStatusId = table.Column<int>(type: "integer", nullable: true),
                    toStatusId = table.Column<int>(type: "integer", nullable: true),
                    accepted = table.Column<bool>(type: "boolean", nullable: false),
                    outcome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    reason = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    httpStatus = table.Column<int>(type: "integer", nullable: false),
                    comment = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    durationMs = table.Column<int>(type: "integer", nullable: false),
                    at = table.Column<DateTime>(type: "timestamp(3) with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_partner_calls", x => x.id);
                    table.ForeignKey(
                        name: "FK_partner_calls_partners_partnerId",
                        column: x => x.partnerId,
                        principalTable: "partners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_partner_calls_at",
                table: "partner_calls",
                column: "at");

            migrationBuilder.CreateIndex(
                name: "IX_partner_calls_ip_at",
                table: "partner_calls",
                columns: new[] { "ip", "at" });

            migrationBuilder.CreateIndex(
                name: "IX_partner_calls_parcelCode",
                table: "partner_calls",
                column: "parcelCode");

            migrationBuilder.CreateIndex(
                name: "IX_partner_calls_partnerId_at",
                table: "partner_calls",
                columns: new[] { "partnerId", "at" });

            migrationBuilder.CreateIndex(
                name: "IX_partners_slug",
                table: "partners",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_partners_tokenHash",
                table: "partners",
                column: "tokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_partners_userId",
                table: "partners",
                column: "userId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "partner_calls");

            migrationBuilder.DropTable(
                name: "partners");
        }
    }
}
