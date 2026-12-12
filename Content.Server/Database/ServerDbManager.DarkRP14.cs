// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Threading;
using System.Threading.Tasks;
using Robust.Shared.Network;

namespace Content.Server.Database;

public partial interface IServerDbManager
{
    Task<List<string>> GetPersistentInventoryAsync(NetUserId userId, CancellationToken cancel = default);
    Task SavePersistentInventoryAsync(NetUserId userId, List<string> items);
}

public sealed partial class ServerDbManager
{
    public Task<List<string>> GetPersistentInventoryAsync(NetUserId userId, CancellationToken cancel = default)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetPersistentInventoryAsync(userId, cancel));
    }

    public Task SavePersistentInventoryAsync(NetUserId userId, List<string> items)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.SavePersistentInventoryAsync(userId, items));
    }
}
