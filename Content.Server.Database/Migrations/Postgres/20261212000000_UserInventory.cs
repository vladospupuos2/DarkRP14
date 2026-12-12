using System;
using Content.Server.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Content.Server.Database.Migrations.Postgres;

[DbContext(typeof(PostgresServerDbContext))]
[Migration("20261212000000_UserInventory")]
public sealed class UserInventory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "user_inventory",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                items_json = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_user_inventory", x => x.user_id));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "user_inventory");
    }
}
