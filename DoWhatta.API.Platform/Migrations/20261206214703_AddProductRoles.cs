using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoWhatta.API.Platform.Migrations
{
    /// <inheritdoc />
    public partial class AddProductRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductRole",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    RoleKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductRole", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductRoleAccess",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductRoleId = table.Column<int>(type: "int", nullable: false),
                    ProductFeatureId = table.Column<int>(type: "int", nullable: false),
                    FeaturePageId = table.Column<int>(type: "int", nullable: true),
                    CanEdit = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductRoleAccess", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductRole_ProductId_RoleKey",
                table: "ProductRole",
                columns: new[] { "ProductId", "RoleKey" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ProductRoleAccess_ProductFeatureId",
                table: "ProductRoleAccess",
                column: "ProductFeatureId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductRoleAccess_ProductRoleId_ProductFeatureId_FeaturePageId",
                table: "ProductRoleAccess",
                columns: new[] { "ProductRoleId", "ProductFeatureId", "FeaturePageId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductRole");

            migrationBuilder.DropTable(
                name: "ProductRoleAccess");
        }
    }
}
