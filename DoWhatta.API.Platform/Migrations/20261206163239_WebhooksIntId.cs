using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DoWhatta.API.Platform.Migrations
{
    /// <inheritdoc />
    public partial class WebhooksIntId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server can't turn a uniqueidentifier column into an int identity in place, so the table is rebuilt:
            // existing rows are copied (in creation order) and get new int ids.
            migrationBuilder.Sql(@"
EXEC sp_rename N'[Webhooks]', N'Webhooks_GuidId';
EXEC sp_rename N'dbo.PK_Webhooks', N'PK_Webhooks_GuidId', N'OBJECT';
CREATE TABLE [Webhooks] (
    [Id] int NOT NULL IDENTITY,
    [EntityName] nvarchar(max) NOT NULL,
    [EventType] nvarchar(max) NOT NULL,
    [CallbackUrl] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetimeoffset NULL,
    [ModifiedAt] datetimeoffset NULL,
    [ModifiedBy] int NULL,
    [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_Webhooks] PRIMARY KEY ([Id])
);
INSERT INTO [Webhooks] ([EntityName], [EventType], [CallbackUrl], [IsActive], [CreatedAt], [ModifiedAt], [ModifiedBy], [IsDeleted])
SELECT [EntityName], [EventType], [CallbackUrl], [IsActive], [CreatedAt], [ModifiedAt], [ModifiedBy], [IsDeleted]
FROM [Webhooks_GuidId]
ORDER BY [CreatedAt], [Id];
DROP TABLE [Webhooks_GuidId];");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Back to a uniqueidentifier key; rows are kept and get new Guid ids.
            migrationBuilder.Sql(@"
EXEC sp_rename N'[Webhooks]', N'Webhooks_IntId';
EXEC sp_rename N'dbo.PK_Webhooks', N'PK_Webhooks_IntId', N'OBJECT';
CREATE TABLE [Webhooks] (
    [Id] uniqueidentifier NOT NULL,
    [EntityName] nvarchar(max) NOT NULL,
    [EventType] nvarchar(max) NOT NULL,
    [CallbackUrl] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetimeoffset NULL,
    [ModifiedAt] datetimeoffset NULL,
    [ModifiedBy] int NULL,
    [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_Webhooks] PRIMARY KEY ([Id])
);
INSERT INTO [Webhooks] ([Id], [EntityName], [EventType], [CallbackUrl], [IsActive], [CreatedAt], [ModifiedAt], [ModifiedBy], [IsDeleted])
SELECT NEWID(), [EntityName], [EventType], [CallbackUrl], [IsActive], [CreatedAt], [ModifiedAt], [ModifiedBy], [IsDeleted]
FROM [Webhooks_IntId];
DROP TABLE [Webhooks_IntId];");
        }
    }
}
