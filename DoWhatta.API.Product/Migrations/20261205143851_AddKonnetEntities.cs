using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoWhatta.API.Product.Migrations
{
    /// <inheritdoc />
    public partial class AddKonnetEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ApplicationContextSnapshot already exists when Platform and Product share one database
            // (created by the Platform baseline). Create it only when this is a separate product database.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[ApplicationContextSnapshot]', N'U') IS NULL
BEGIN
    CREATE TABLE [ApplicationContextSnapshot] (
        [Id] int NOT NULL IDENTITY,
        [ProductId] int NOT NULL,
        [Version] int NOT NULL,
        [IsActive] bit NOT NULL,
        [PublishedAt] datetimeoffset NOT NULL,
        [PayloadJson] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_ApplicationContextSnapshot] PRIMARY KEY ([Id])
    );
    CREATE INDEX [IX_ApplicationContextSnapshot_ProductId_IsActive] ON [ApplicationContextSnapshot] ([ProductId], [IsActive]);
    CREATE UNIQUE INDEX [IX_ApplicationContextSnapshot_ProductId_Version] ON [ApplicationContextSnapshot] ([ProductId], [Version]);
END");

            migrationBuilder.CreateTable(
                name: "ApartmentAvailability",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    ApartmentId = table.Column<int>(type: "int", nullable: false),
                    IsListingEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EnableEntireWeek = table.Column<bool>(type: "bit", nullable: false),
                    AvailableDays = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StartTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    EndTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    EnableForMonth = table.Column<bool>(type: "bit", nullable: false),
                    ValidFrom = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValidTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsSuspended = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApartmentAvailability", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Booking",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    BrandId = table.Column<int>(type: "int", nullable: false),
                    ApartmentId = table.Column<int>(type: "int", nullable: false),
                    EventId = table.Column<int>(type: "int", nullable: false),
                    BookingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TimeSlot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CampaignNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Booking", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Brand",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    BrandName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Industry = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Website = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ContactName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brand", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PartnerTask",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    FieldPartnerId = table.Column<int>(type: "int", nullable: false),
                    ApartmentId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    TaskType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    ScheduledDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    EndTime = table.Column<TimeSpan>(type: "time", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartnerTask", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductUserAuthorization",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlatformUserId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OrganizationId = table.Column<long>(type: "bigint", nullable: false),
                    ProductId = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductUserAuthorization", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PromotionPost",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrganizationId = table.Column<int>(type: "int", nullable: false),
                    BrandId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TargetLocation = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    VenueTypes = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BudgetMin = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    BudgetMax = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    OfferToApartment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromotionPost", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductUserPermission",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductUserAuthorizationId = table.Column<int>(type: "int", nullable: false),
                    PermissionCode = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsGranted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductUserPermission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductUserPermission_ProductUserAuthorization_ProductUserAuthorizationId",
                        column: x => x.ProductUserAuthorizationId,
                        principalTable: "ProductUserAuthorization",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductUserRole",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductUserAuthorizationId = table.Column<int>(type: "int", nullable: false),
                    RoleCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductUserRole", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductUserRole_ProductUserAuthorization_ProductUserAuthorizationId",
                        column: x => x.ProductUserAuthorizationId,
                        principalTable: "ProductUserAuthorization",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApartmentAvailability_OrganizationId",
                table: "ApartmentAvailability",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_ApartmentAvailability_OrganizationId_ApartmentId",
                table: "ApartmentAvailability",
                columns: new[] { "OrganizationId", "ApartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Booking_OrganizationId",
                table: "Booking",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_Booking_OrganizationId_ApartmentId",
                table: "Booking",
                columns: new[] { "OrganizationId", "ApartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Booking_OrganizationId_BrandId",
                table: "Booking",
                columns: new[] { "OrganizationId", "BrandId" });

            migrationBuilder.CreateIndex(
                name: "IX_Booking_OrganizationId_EventId",
                table: "Booking",
                columns: new[] { "OrganizationId", "EventId" });

            migrationBuilder.CreateIndex(
                name: "IX_Brand_OrganizationId",
                table: "Brand",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_PartnerTask_OrganizationId",
                table: "PartnerTask",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_PartnerTask_OrganizationId_ApartmentId",
                table: "PartnerTask",
                columns: new[] { "OrganizationId", "ApartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerTask_OrganizationId_FieldPartnerId",
                table: "PartnerTask",
                columns: new[] { "OrganizationId", "FieldPartnerId" });

            migrationBuilder.CreateIndex(
                name: "UX_ProductUserAuthorization_UserOrgProduct",
                table: "ProductUserAuthorization",
                columns: new[] { "PlatformUserId", "OrganizationId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ProductUserPermission_UserPermission",
                table: "ProductUserPermission",
                columns: new[] { "ProductUserAuthorizationId", "PermissionCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ProductUserRole_UserRole",
                table: "ProductUserRole",
                columns: new[] { "ProductUserAuthorizationId", "RoleCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PromotionPost_OrganizationId",
                table: "PromotionPost",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_PromotionPost_OrganizationId_BrandId",
                table: "PromotionPost",
                columns: new[] { "OrganizationId", "BrandId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApartmentAvailability");
            // ApplicationContextSnapshot is shared with the Platform context; it is not dropped here.

            migrationBuilder.DropTable(
                name: "Booking");

            migrationBuilder.DropTable(
                name: "Brand");

            migrationBuilder.DropTable(
                name: "PartnerTask");

            migrationBuilder.DropTable(
                name: "ProductUserPermission");

            migrationBuilder.DropTable(
                name: "ProductUserRole");

            migrationBuilder.DropTable(
                name: "PromotionPost");

            migrationBuilder.DropTable(
                name: "ProductUserAuthorization");
        }
    }
}
