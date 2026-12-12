// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Database;
using Content.Server.Implants;
using Content.Shared.GameTicking;
using Content.Shared.Implants.Components;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Server.Player;
using Robust.Shared.Asynchronous;
using Robust.Shared.Containers;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._DarkRP14.Inventory;

public sealed class PersistentInventorySystem : EntitySystem
{
    private const string StorageImplantId = "StorageImplant";

    [Dependency] private readonly IServerDbManager _database = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly ITaskManager _taskManager = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly SubdermalImplantSystem _implants = default!;
    [Dependency] private readonly SharedStorageSystem _storage = default!;

    private ISawmill _sawmill = default!;

    public override void Initialize()
    {
        base.Initialize();
        _sawmill = IoCManager.Resolve<ILogManager>().GetSawmill("darkrp14.persistent_inventory");
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<PlayerDetachedEvent>(OnPlayerDetached);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestartCleanup);
        _players.PlayerStatusChanged += OnPlayerStatusChanged;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _players.PlayerStatusChanged -= OnPlayerStatusChanged;
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        var implant = EnsureStorageImplant(args.Entity);
        if (implant == null)
            return;

        LoadInventory(args.Player.UserId, args.Entity);
    }

    private void OnPlayerDetached(PlayerDetachedEvent args)
    {
        SaveInventory(args.Player.UserId, args.Entity);
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs args)
    {
        if (args.NewStatus is not (SessionStatus.Disconnected or SessionStatus.Zombie)
            || args.Session.AttachedEntity is not { } entity)
            return;

        SaveInventory(args.Session.UserId, entity);
    }

    private void OnRoundRestartCleanup(RoundRestartCleanupEvent args)
    {
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is { } entity)
                SaveInventory(session.UserId, entity);
        }
    }

    private EntityUid? EnsureStorageImplant(EntityUid owner)
    {
        if (TryFindStorageImplant(owner, out var existing))
            return existing;

        if (_implants.AddImplant(owner, StorageImplantId) is not { } added)
        {
            _sawmill.Error("Failed to add storage implant to {Entity}.", ToPrettyString(owner));
            return null;
        }

        return added;
    }

    private bool TryFindStorageImplant(EntityUid owner, out EntityUid implant)
    {
        implant = default;
        if (!TryComp<ImplantedComponent>(owner, out var implanted))
            return false;

        foreach (var contained in implanted.ImplantContainer.ContainedEntities)
        {
            if (!HasComp<StorageImplantComponent>(contained) || !HasComp<StorageComponent>(contained))
                continue;

            implant = contained;
            return true;
        }

        return false;
    }

    private async void LoadInventory(NetUserId userId, EntityUid owner)
    {
        List<string> products;
        try
        {
            products = await _database.GetPersistentInventoryAsync(userId);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Failed loading persistent inventory for {userId}: {e}");
            return;
        }

        _taskManager.RunOnMainThread(() => RestoreInventory(userId, owner, products));
    }

    private void RestoreInventory(NetUserId userId, EntityUid owner, List<string> products)
    {
        if (!Exists(owner)
            || !_players.TryGetSessionByEntity(owner, out var session)
            || session.UserId != userId
            || !TryFindStorageImplant(owner, out var implant)
            || !TryComp<StorageComponent>(implant, out var storage)
            || storage.Container.ContainedEntities.Count != 0)
            return;

        foreach (var product in products)
        {
            if (!_prototypes.HasIndex<EntityPrototype>(product))
            {
                _sawmill.Warning("Skipping unknown stored item prototype {Prototype} for {UserId}.", product, userId);
                continue;
            }

            var spawned = Spawn(product, Transform(owner).Coordinates);
            if (!_storage.Insert(implant, spawned, out _, storageComp: storage, playSound: false))
            {
                _sawmill.Warning("Could not insert restored item {Prototype} into storage implant of {Owner}.", product, ToPrettyString(owner));
                Del(spawned);
            }
        }

        _sawmill.Info("Restored {Count} persistent inventory entries for user {UserId} into {Owner}.",
            products.Count, userId, ToPrettyString(owner));
    }

    private void SaveInventory(NetUserId userId, EntityUid owner)
    {
        if (!TryFindStorageImplant(owner, out var implant)
            || !TryComp<StorageComponent>(implant, out var storage))
            return;

        var products = storage.Container.ContainedEntities
            .Select(item => MetaData(item).EntityPrototype?.ID)
            .OfType<string>()
            .ToList();

        SaveInventoryAsync(userId, products);
    }

    private async void SaveInventoryAsync(NetUserId userId, List<string> products)
    {
        try
        {
            await _database.SavePersistentInventoryAsync(userId, products);
            _sawmill.Info("Saved {Count} persistent inventory entries for user {UserId}.", products.Count, userId);
        }
        catch (Exception e)
        {
            _sawmill.Error($"Failed saving persistent inventory for {userId}: {e}");
        }
    }
}
