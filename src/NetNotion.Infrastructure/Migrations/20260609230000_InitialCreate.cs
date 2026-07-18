using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NetNotion.Infrastructure.Migrations;

public partial class InitialCreate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            create table if not exists users (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "Email" varchar(320) not null,
              "DisplayName" varchar(120) not null,
              "PasswordHash" text not null
            );
            create unique index if not exists ix_users_email on users ("Email");

            create table if not exists refresh_tokens (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "UserId" uuid not null,
              "TokenHash" varchar(128) not null,
              "ExpiresAt" timestamptz not null,
              "RevokedAt" timestamptz null
            );
            create unique index if not exists ix_refresh_tokens_token_hash on refresh_tokens ("TokenHash");

            create table if not exists workspaces (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "IsDeleted" boolean not null,
              "DeletedAt" timestamptz null,
              "DeletedById" uuid null,
              "Name" varchar(160) not null
            );

            create table if not exists workspace_members (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "WorkspaceId" uuid not null,
              "UserId" uuid not null,
              "Role" varchar(32) not null
            );
            create unique index if not exists ix_workspace_members_workspace_user on workspace_members ("WorkspaceId", "UserId");

            create table if not exists pages (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "IsDeleted" boolean not null,
              "DeletedAt" timestamptz null,
              "DeletedById" uuid null,
              "WorkspaceId" uuid not null,
              "ParentPageId" uuid null,
              "Title" varchar(240) not null,
              "SortKey" varchar(128) not null,
              "IsFavorite" boolean not null,
              "Version" bigint not null
            );
            create index if not exists ix_pages_tree on pages ("WorkspaceId", "ParentPageId", "SortKey");
            create index if not exists ix_pages_deleted on pages ("IsDeleted");

            create table if not exists blocks (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "IsDeleted" boolean not null,
              "DeletedAt" timestamptz null,
              "DeletedById" uuid null,
              "PageId" uuid not null,
              "ParentBlockId" uuid null,
              "Type" varchar(32) not null,
              "Content" jsonb not null,
              "SortKey" varchar(128) not null,
              "Version" bigint not null
            );
            create index if not exists ix_blocks_tree on blocks ("PageId", "ParentBlockId", "SortKey");
            create index if not exists ix_blocks_content_fts on blocks using gin (to_tsvector('english', "Content"::text));

            create table if not exists page_permissions (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "PageId" uuid not null,
              "UserId" uuid not null,
              "Access" varchar(32) not null
            );
            create unique index if not exists ix_page_permissions_page_user on page_permissions ("PageId", "UserId");

            create table if not exists public_share_links (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "PageId" uuid not null,
              "TokenHash" varchar(128) not null,
              "IsEnabled" boolean not null
            );
            create unique index if not exists ix_public_share_links_token_hash on public_share_links ("TokenHash");

            create table if not exists page_versions (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "PageId" uuid not null,
              "Version" bigint not null,
              "Snapshot" jsonb not null,
              "Reason" varchar(120) not null,
              "SnapshotCreatedById" uuid not null
            );
            create index if not exists ix_page_versions_page_version on page_versions ("PageId", "Version");

            create table if not exists comment_threads (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "PageId" uuid not null,
              "BlockId" uuid null,
              "SelectedText" varchar(512) null,
              "IsResolved" boolean not null
            );
            create index if not exists ix_comment_threads_anchor on comment_threads ("PageId", "BlockId");

            create table if not exists comments (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "ThreadId" uuid not null,
              "AuthorId" uuid not null,
              "Body" varchar(4000) not null
            );

            create table if not exists notifications (
              "Id" uuid primary key,
              "CreatedAt" timestamptz not null,
              "CreatedById" uuid null,
              "UpdatedAt" timestamptz null,
              "UpdatedById" uuid null,
              "RecipientId" uuid not null,
              "Kind" varchar(80) not null,
              "Title" varchar(200) not null,
              "Body" varchar(1000) not null,
              "PageId" uuid null,
              "Read" boolean not null
            );
            create index if not exists ix_notifications_recipient on notifications ("RecipientId", "Read", "CreatedAt");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            drop table if exists notifications;
            drop table if exists comments;
            drop table if exists comment_threads;
            drop table if exists page_versions;
            drop table if exists public_share_links;
            drop table if exists page_permissions;
            drop table if exists blocks;
            drop table if exists pages;
            drop table if exists workspace_members;
            drop table if exists workspaces;
            drop table if exists refresh_tokens;
            drop table if exists users;
            """);
    }
}
