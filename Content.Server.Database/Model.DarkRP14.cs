// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

public abstract partial class ServerDbContext
{
    public DbSet<PersistentUserInventory> PersistentUserInventories { get; set; } = default!;

    private static void DarkRP14OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PersistentUserInventory>()
            .HasKey(inventory => inventory.UserId);

        modelBuilder.Entity<PersistentUserInventory>()
            .Property(inventory => inventory.UserId)
            .ValueGeneratedNever();
    }
}

[Table("user_inventory")]
public sealed class PersistentUserInventory
{
    [Key]
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Required]
    [Column("items_json", TypeName = "text")]
    public string ItemsJson { get; set; } = "[]";
}
