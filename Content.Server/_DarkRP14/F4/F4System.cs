// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Server.Clothing.Systems;
using Content.Server.CartridgeLoader;
using Content.Shared.Access.Components;
using Content.Shared.CartridgeLoader;
using Content.Shared.Access.Systems;
using Content.Shared.Inventory;
using Content.Shared.Hands.EntitySystems;
using Content.Shared._DarkRP14.F4;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.PDA;
using Content.Shared.Roles;
using Content.Shared.Storage;
using Content.Shared.Storage.Components;
using Content.Shared.Tag;
using Content.Shared.Hands.Components;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.Player;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._DarkRP14.F4;

public sealed class F4System : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly OutfitSystem _outfits = default!;
    [Dependency] private readonly SharedMindSystem _minds = default!;
    [Dependency] private readonly SharedRoleSystem _roles = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedIdCardSystem _idCards = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly TagSystem _tags = default!;
    [Dependency] private readonly CartridgeLoaderSystem _cartridges = default!;
    [Dependency] private readonly DarkRP14CriminalRecordsSystem _criminalRecords = default!;
    private static readonly ProtoId<TagPrototype> AllowDropTag = "Allow4drop";
    private static readonly HashSet<string> PreservedJobSlots = new(StringComparer.Ordinal)
    {
        "id",
        "pocket1",
        "pocket2",
        "suitstorage",
        "back",
    };
    private ISawmill _sawmill = default!;

    public override void Initialize()
    {
        base.Initialize();
        _sawmill = IoCManager.Resolve<ILogManager>().GetSawmill("darkrp14.f4");
        SubscribeLocalEvent<F4Component, ComponentStartup>(OnF4Startup);
        Subs.BuiEvents<F4Component>(F4UiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnBoundUIOpened);
        });
        SubscribeLocalEvent<F4Component, F4SelectJobMessage>(OnSelectJob);
        SubscribeLocalEvent<F4Component, F4SpawnEntityMessage>(OnSpawnEntity);
        SubscribeLocalEvent<F4PdaCartridgeComponent, CartridgeMessageEvent>(OnPdaCartridgeMessage);
        SubscribeLocalEvent<F4PdaCartridgeComponent, CartridgeUiReadyEvent>(OnPdaCartridgeUiReady);
    }

    private void OnF4Startup(EntityUid uid, F4Component component, ComponentStartup args)
    {
        _sawmill.Info("F4 component started on {Entity}; configured shops=[{Shops}].",
            ToPrettyString(uid), string.Join(", ", component.ShopLists));
        UpdateShopLists(uid, GetCardJob(uid));
    }

    private void OnPdaCartridgeUiReady(EntityUid cartridge, F4PdaCartridgeComponent component, ref CartridgeUiReadyEvent args)
    {
        if (!TryComp<PdaComponent>(args.Loader, out var pda)
            || pda.PdaOwner is not { } owner
            || !HasComp<F4Component>(owner))
            return;

        var state = BuildUiState(owner);
        if (TryComp<CartridgeLoaderComponent>(args.Loader, out var loader))
            _cartridges.UpdateCartridgeUiState(args.Loader, state, loader: loader);
    }

    private void OnPdaCartridgeMessage(EntityUid cartridge, F4PdaCartridgeComponent component, ref CartridgeMessageEvent args)
    {
        if (args is F4PdaRequestStateMessage)
        {
            if (TryComp<F4Component>(args.Actor, out _))
            {
                UpdateUi(args.Actor);
            }
            return;
        }

        if (!TryComp<F4Component>(args.Actor, out var f4))
            return;

        switch (args)
        {
            case F4PdaSelectJobMessage select when component.Kind == F4PdaCartridgeKind.Jobs:
                OnSelectJob(args.Actor, f4, new F4SelectJobMessage(select.JobId) { Actor = args.Actor });
                break;
            case F4PdaSpawnItemMessage spawn when component.Kind is F4PdaCartridgeKind.Entities or F4PdaCartridgeKind.Weapons:
                OnSpawnEntity(args.Actor, f4, new F4SpawnEntityMessage(spawn.ItemId, component.Kind == F4PdaCartridgeKind.Weapons) { Actor = args.Actor });
                break;
        }
    }

    private void OnBoundUIOpened(EntityUid uid, F4Component component, BoundUIOpenedEvent args)
    {
        _sawmill.Info("F4 BUI opened for {Entity} by {User}; key={Key}.",
            ToPrettyString(uid), ToPrettyString(args.Actor), args.UiKey);
        UpdateUi(uid);
    }

    private void OnSelectJob(EntityUid uid, F4Component component, F4SelectJobMessage args)
    {
        _sawmill.Info("F4 job selection clicked: entity={Entity}, actor={Actor}, job={JobId}.",
            ToPrettyString(uid), ToPrettyString(args.Actor), args.JobId);
        if (args.Actor != uid || !TryComp<InventoryComponent>(uid, out _)
            || !_prototypes.TryIndex<JobPrototype>(args.JobId, out var job)
            || job.StartingGear is not { } gear)
            return;

        if (!_players.TryGetSessionByEntity(uid, out var session))
            return;

        var preservedItems = CapturePreservedItems(uid, session);
        DeleteJobChangeItems(session);
        var itemsBeforeOutfit = CollectInventoryItems(uid);
        if (!_outfits.SetOutfit(uid, gear, doSpecial: true, preservedSlots: PreservedJobSlots,
                routePocketLoadoutsToBackpack: true, onItemSpawned: item => MarkForJobChangeRemoval(item, session.UserId)))
            return;

        RestorePreservedItems(uid, preservedItems);
        MarkNewJobItems(uid, session.UserId, itemsBeforeOutfit);
        if (job.ID == "SecurityOfficer")
            EnsureComp<DarkRP14SecurityComponent>(uid);
        else
            RemComp<DarkRP14SecurityComponent>(uid);
        if (!TryGetInventoryIdCard(uid, out var idCard))
            return;

        idCard.Comp.JobPrototype = job.ID;
        idCard.Comp.JobTitle = job.Name;
        component.SelectedJob = job.ID;
        Dirty(uid, component);
        _idCards.TryChangeJobDepartment(idCard, job);
        Dirty(idCard, idCard.Comp);
        UpdateShopLists(uid, job);
        _criminalRecords.SyncForJob(uid, job.ID);
        RemoveUnavailablePurchases(uid, session, component);

        if (_minds.TryGetMind(uid, out var mindId, out _))
            _roles.MindAddJobRole(mindId, silent: true, jobPrototype: job.ID);

        UpdateUi(uid);
    }

    private void OnSpawnEntity(EntityUid uid, F4Component component, F4SpawnEntityMessage args)
    {
        _sawmill.Info("F4 item selection clicked: entity={Entity}, actor={Actor}, item={Item}, weapon={Weapon}.",
            ToPrettyString(uid), ToPrettyString(args.Actor), args.EntityId, args.Weapon);
        if (args.Actor != uid || !TryComp<TransformComponent>(uid, out var transform))
            return;

        if (!IsAllowed(uid, args.EntityId, args.Weapon))
        {
            _sawmill.Warning("F4 item selection rejected: entity={Entity}, item={Item}, weapon={Weapon}.",
                ToPrettyString(uid), args.EntityId, args.Weapon);
            return;
        }

        if (!_players.TryGetSessionByEntity(uid, out var session))
            return;

        var spawnCoordinates = args.Weapon
            ? transform.Coordinates
            : transform.Coordinates.Offset(new Vector2(0.5f, 0f));
        var spawned = Spawn(args.EntityId, spawnCoordinates);
        var purchased = AddComp<F4PurchasedComponent>(spawned);
        purchased.OwnerSession = session;
        purchased.ProductId = args.EntityId;
        purchased.Weapon = args.Weapon;
        MarkForJobChangeRemoval(spawned, session.UserId);

        if (args.Weapon)
            _hands.TryPickupAnyHand(uid, spawned);
    }

    private Dictionary<string, EntityUid> CapturePreservedItems(EntityUid uid, ICommonSession session)
    {
        var preserved = new Dictionary<string, EntityUid>(StringComparer.Ordinal);
        foreach (var slot in PreservedJobSlots)
        {
            if (!_inventory.TryGetSlotEntity(uid, slot, out var item) || item is not { } itemUid)
                continue;

            if (TryComp<DarkRP14JobChangeItemComponent>(itemUid, out var marker) && marker.OwnerUserId == session.UserId)
                continue;

            preserved[slot] = itemUid;
        }

        return preserved;
    }

    private void RestorePreservedItems(EntityUid uid, IReadOnlyDictionary<string, EntityUid> items)
    {
        foreach (var (slot, item) in items)
        {
            if (!Exists(item) || TerminatingOrDeleted(item))
                continue;

            if (_inventory.TryGetSlotEntity(uid, slot, out var current) && current is { } currentUid)
            {
                if (currentUid == item)
                    continue;

                if (!_inventory.TryUnequip(uid, slot, out _, silent: true, force: true))
                    continue;

                QueueDel(currentUid);
            }

            _inventory.TryEquip(uid, item, slot, silent: true, force: true);
        }
    }

    private HashSet<EntityUid> CollectInventoryItems(EntityUid uid)
    {
        var found = new HashSet<EntityUid>();
        var pending = new Stack<EntityUid>();
        var slots = _inventory.GetSlotEnumerator(uid);
        while (slots.NextItem(out var item))
        {
            pending.Push(item);
        }

        if (TryComp<HandsComponent>(uid, out var hands))
        {
            foreach (var hand in _hands.EnumerateHands((uid, hands)))
            {
                if (_hands.TryGetHeldItem((uid, hands), hand, out var held))
                    pending.Push(held.Value);
            }
        }

        while (pending.TryPop(out var item))
        {
            if (!found.Add(item) || !TryComp<StorageComponent>(item, out var storage))
                continue;

            foreach (var contained in storage.Container.ContainedEntities)
            {
                pending.Push(contained);
            }
        }

        return found;
    }

    private void MarkNewJobItems(EntityUid uid, NetUserId ownerUserId, HashSet<EntityUid> itemsBeforeOutfit)
    {
        foreach (var item in CollectInventoryItems(uid))
        {
            if (itemsBeforeOutfit.Contains(item))
                continue;

            MarkForJobChangeRemoval(item, ownerUserId);
        }
    }

    private void MarkForJobChangeRemoval(EntityUid item, NetUserId ownerUserId)
    {
        var marker = EnsureComp<DarkRP14JobChangeItemComponent>(item);
        marker.OwnerUserId = ownerUserId;
        _tags.RemoveTag(item, AllowDropTag);
    }

    private void DeleteJobChangeItems(ICommonSession session)
    {
        var query = EntityQueryEnumerator<DarkRP14JobChangeItemComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (marker.OwnerUserId != session.UserId)
                continue;

            _sawmill.Info("Deleting job-change item {Item} for session {Session}.", ToPrettyString(uid), session.Name);
            QueueDel(uid);
        }
    }

    private void UpdateUi(EntityUid uid)
    {
        var state = BuildUiState(uid);
        if (_ui.HasUi(uid, F4UiKey.Key))
            _ui.SetUiState(uid, F4UiKey.Key, state);

        UpdatePdaCartridgeStates(uid, state);
    }

    private void UpdatePdaCartridgeStates(EntityUid owner, F4UiState state)
    {
        if (!_inventory.TryGetSlotEntity(owner, "id", out var pdaUid)
            || pdaUid is not { } pda
            || !TryComp<CartridgeLoaderComponent>(pda, out var loader))
            return;

        foreach (var program in _cartridges.GetInstalled(pda))
        {
            if (HasComp<F4PdaCartridgeComponent>(program))
                _cartridges.UpdateCartridgeUiState(pda, state, loader: loader);
        }
    }

    public F4UiState BuildUiState(EntityUid uid)
    {
        var currentJob = GetCardJob(uid);
        if (TryComp<F4Component>(uid, out var f4Component))
        {
            f4Component.SelectedJob = currentJob?.ID;
            Dirty(uid, f4Component);
        }

        UpdateShopLists(uid, currentJob);
        var departments = new List<F4DepartmentData>();
        foreach (var department in _prototypes.EnumeratePrototypes<DepartmentPrototype>()
                     .Where(department => !department.EditorHidden)
                     .OrderBy(department => department, DepartmentUIComparer.Instance))
        {
            var jobs = department.Roles
                .Select(jobId => _prototypes.TryIndex<JobPrototype>(jobId, out var job) ? job : null)
                .OfType<JobPrototype>()
                .Where(job => job.SetPreference)
                .OrderBy(job => job, JobUIComparer.Instance)
                .Select(job => new F4JobData(
                    job.ID,
                    job.LocalizedName,
                    job.LocalizedDescription ?? string.Empty,
                    department.ID))
                .ToList();

            if (jobs.Count == 0)
                continue;

            departments.Add(new F4DepartmentData(
                department.ID,
                Loc.GetString(department.Name),
                Loc.GetString(department.Description),
                department.Color.ToHex(),
                jobs));
        }

        if (!TryComp<F4Component>(uid, out var component))
            return new F4UiState(departments, [], [], [], currentJob?.ID ?? string.Empty);

        var entities = component.ShopLists
            .SelectMany(id => _prototypes.TryIndex(id, out F4ShopListPrototype? shop) ? shop.Entities : [])
            .Distinct()
            .Select(GetItemData)
            .ToList();
        var weapons = component.ShopLists
            .SelectMany(id => _prototypes.TryIndex(id, out F4ShopListPrototype? shop) ? shop.Weapons : [])
            .Distinct()
            .Select(GetItemData)
            .ToList();
        var shops = component.ShopLists
            .Select(id => _prototypes.TryIndex(id, out F4ShopListPrototype? shop) ? new F4ShopData(
                shop.ID,
                Loc.GetString(shop.Name),
                Loc.GetString(shop.Description),
                shop.Entities.Select(entity => entity.Id).ToList(),
                shop.Weapons.Select(weapon => weapon.Id).ToList()) : null)
            .OfType<F4ShopData>()
            .ToList();

        _sawmill.Debug("F4 state for {Entity}: job={Job}; departments={DepartmentCount}; shops={ShopCount}; entities={EntityCount}; weapons={WeaponCount}.",
            ToPrettyString(uid), currentJob?.ID ?? "<none>", departments.Count, shops.Count, entities.Count, weapons.Count);
        foreach (var department in departments)
        {
            _sawmill.Debug("F4 department {DepartmentId} ({DepartmentName}): jobs=[{Jobs}].",
                department.Id, department.Name, string.Join(", ", department.Jobs.Select(job => $"{job.Id}:{job.Name}")));
        }

        foreach (var shop in shops)
        {
            _sawmill.Debug("F4 shop {ShopId} ({ShopName}): entities=[{Entities}], weapons=[{Weapons}].",
                shop.Id, shop.Name, string.Join(", ", shop.Entities), string.Join(", ", shop.Weapons));
        }

        _sawmill.Info("F4 sending state for {Entity}: departments={Departments}, shops={Shops}, entities={Entities}, weapons={Weapons}, job={Job}.",
            ToPrettyString(uid), departments.Count, shops.Count, entities.Count, weapons.Count, currentJob?.ID ?? "<none>");
        return new F4UiState(departments, shops, entities, weapons, currentJob?.ID ?? string.Empty);
    }

    private void UpdateShopLists(EntityUid uid, JobPrototype? job)
    {
        if (!TryComp<F4Component>(uid, out var component))
            return;

        var defaults = new[] { new ProtoId<F4ShopListPrototype>("DefaultWeaponShopList"), new ProtoId<F4ShopListPrototype>("DefaultEntityShopList") };
        component.ShopLists.RemoveAll(shop => !defaults.Contains(shop));
        foreach (var shop in defaults)
        {
            if (!component.ShopLists.Contains(shop))
                component.ShopLists.Add(shop);
        }

        if (job != null)
        {
            foreach (var shop in job.F4ShopLists)
            {
                if (!component.ShopLists.Contains(shop))
                    component.ShopLists.Add(shop);
            }
        }

        Dirty(uid, component);
    }

    private void RemoveUnavailablePurchases(EntityUid owner, ICommonSession session, F4Component component)
    {
        var available = component.ShopLists
            .SelectMany(id => _prototypes.TryIndex(id, out F4ShopListPrototype? shop)
                ? shop.Entities.Concat(shop.Weapons)
                : [])
            .Select(id => id.Id)
            .ToHashSet();

        var removed = 0;
        var query = EntityQueryEnumerator<F4PurchasedComponent>();
        while (query.MoveNext(out var item, out var purchased))
        {
            if (purchased.OwnerSession != session || available.Contains(purchased.ProductId))
                continue;

            _sawmill.Info("Removing F4 purchase {Item} ({Product}) owned by {Session}: unavailable for selected job {Job}.",
                ToPrettyString(item), purchased.ProductId, session.Name, component.SelectedJob?.Id ?? "<none>");
            QueueDel(item);
            removed++;
        }

        _sawmill.Info("F4 purchase cleanup for {Owner}, job={Job}: removed={Removed}, availableProducts={Available}.",
            ToPrettyString(owner), component.SelectedJob?.Id ?? "<none>", removed, available.Count);
    }

    private bool IsAllowed(EntityUid uid, string entityId, bool weapon)
    {
        if (!TryComp<F4Component>(uid, out var component))
            return false;

        return component.ShopLists
            .SelectMany(id => _prototypes.TryIndex(id, out F4ShopListPrototype? shop)
                ? weapon ? shop.Weapons : shop.Entities
                : [])
            .Any(id => id.Id == entityId);
    }

    private F4ItemData GetItemData(EntProtoId id)
    {
        if (!_prototypes.TryIndex(id, out var prototype))
            return new F4ItemData(id, id, string.Empty);

        return new F4ItemData(id, Loc.GetString(prototype.Name), Loc.GetString(prototype.Description));
    }

    private bool TryGetInventoryIdCard(EntityUid uid, out Entity<IdCardComponent> idCard)
    {
        idCard = default;
        if (!_inventory.TryGetSlotEntity(uid, "id", out var idUid) || idUid is null)
            return false;

        return _idCards.TryGetIdCard(idUid.Value, out idCard);
    }

    private JobPrototype? GetCardJob(EntityUid uid)
    {
        return TryGetInventoryIdCard(uid, out var idCard)
               && idCard.Comp.JobPrototype is { } jobId
               && _prototypes.TryIndex<JobPrototype>(jobId, out var job)
            ? job
            : null;
    }
}
