using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoWhatta.API.Product.Migrations
{
    /// <inheritdoc />
    public partial class AddOrganizationSnapshotPin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // OrganizationSnapshotPin is created by the Platform migration when Platform and Product share one
            // database (the runtime reads the pins Studio writes). Create it only when this is a separate database.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[OrganizationSnapshotPin]', N'U') IS NULL
BEGIN
    CREATE TABLE [OrganizationSnapshotPin] (
        [Id] int NOT NULL IDENTITY,
        [OrganizationId] int NOT NULL,
        [ProductId] int NOT NULL,
        [SnapshotId] int NOT NULL,
        [CreatedAt] datetimeoffset NULL,
        [ModifiedAt] datetimeoffset NULL,
        [ModifiedBy] int NULL,
        CONSTRAINT [PK_OrganizationSnapshotPin] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_OrganizationSnapshotPin_OrganizationId_ProductId] ON [OrganizationSnapshotPin] ([OrganizationId], [ProductId]);
    CREATE INDEX [IX_OrganizationSnapshotPin_SnapshotId] ON [OrganizationSnapshotPin] ([SnapshotId]);
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // OrganizationSnapshotPin is shared with the Platform context; it is not dropped here.
        }
    }
}
