// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Robust.Shared.Network;

namespace Content.Server.Database;

public abstract partial class ServerDbBase
{
    public async Task<List<string>> GetPersistentInventoryAsync(NetUserId userId, CancellationToken cancel = default)
    {
        await using var db = await GetDb(cancel);
        var json = await db.DbContext.PersistentUserInventories
            .AsNoTracking()
            .Where(row => row.UserId == userId.UserId)
            .Select(row => row.ItemsJson)
            .SingleOrDefaultAsync(cancel);

        if (string.IsNullOrWhiteSpace(json))
            return new List<string>();

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch (JsonException)
        {
            _opsLog.Error($"Could not deserialize persistent inventory for user {userId}.");
            return new List<string>();
        }
    }

    public async Task SavePersistentInventoryAsync(NetUserId userId, List<string> items)
    {
        await using var db = await GetDb();
        var context = db.DbContext;
        var json = JsonSerializer.Serialize(items);
        var row = await context.PersistentUserInventories
            .SingleOrDefaultAsync(inventory => inventory.UserId == userId.UserId);

        if (row == null)
        {
            context.PersistentUserInventories.Add(new PersistentUserInventory
            {
                UserId = userId.UserId,
                ItemsJson = json,
            });
        }
        else
        {
            row.ItemsJson = json;
        }

        await context.SaveChangesAsync();
    }
}
