using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoWhatta.API.Platform.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationSnapshotPin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrganizationSnapshotPin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    SnapshotId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationSnapshotPin", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationSnapshotPin_OrganizationId_ProductId",
                table: "OrganizationSnapshotPin",
                columns: new[] { "OrganizationId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationSnapshotPin_SnapshotId",
                table: "OrganizationSnapshotPin",
                column: "SnapshotId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrganizationSnapshotPin");
        }
    }
}
