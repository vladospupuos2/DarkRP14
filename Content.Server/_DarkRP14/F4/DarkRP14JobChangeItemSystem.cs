// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Storage;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Throwing;
using Content.Shared.Strip.Components;
using Robust.Server.Player;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Content.Shared.Tag;

namespace Content.Server._DarkRP14.F4;

public sealed class DarkRP14JobChangeItemSystem : EntitySystem
{
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedStorageSystem _storage = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly TagSystem _tags = default!;

    private static readonly ProtoId<TagPrototype> AllowDropTag = "Allow4drop";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DarkRP14JobChangeItemComponent, BeforeItemStrippedEvent>(OnBeforeItemStripped);
        SubscribeLocalEvent<DarkRP14JobChangeItemComponent, DroppedEvent>(OnDropped);
        SubscribeLocalEvent<DarkRP14JobChangeItemComponent, ThrowItemAttemptEvent>(OnThrowItemAttempt);
        SubscribeLocalEvent<DarkRP14JobChangeItemComponent, EntParentChangedMessage>(OnParentChanged);
        SubscribeLocalEvent<HandsComponent, DropAttemptEvent>(OnOwnerDropAttempt);
    }

    private void OnBeforeItemStripped(EntityUid uid, DarkRP14JobChangeItemComponent component, ref BeforeItemStrippedEvent args)
    {
        if (!_tags.HasTag(uid, AllowDropTag))
            args.Cancelled = true;
    }

    private void OnOwnerDropAttempt(EntityUid owner, HandsComponent hands, ref DropAttemptEvent args)
    {
        if (hands.ActiveHandId == null
            || !_hands.TryGetHeldItem((owner, hands), hands.ActiveHandId, out var held)
            || !TryComp<DarkRP14JobChangeItemComponent>(held, out var component)
            || _tags.HasTag(held.Value, AllowDropTag)
            || !_players.TryGetSessionByEntity(owner, out var session)
            || session.UserId != component.OwnerUserId)
            return;

        args.Cancel();
        ReturnToOwner(held.Value, owner);
    }

    private void OnParentChanged(EntityUid uid, DarkRP14JobChangeItemComponent component, ref EntParentChangedMessage args)
    {
        if (_tags.HasTag(uid, AllowDropTag))
            return;

        if (TryComp<MetaDataComponent>(uid, out var currentMeta) && (currentMeta.Flags & MetaDataFlags.InContainer) != 0)
            return;

        if (!_players.TryGetSessionById(component.OwnerUserId, out var ownerSession)
            || ownerSession.AttachedEntity is not { } owner
            || !Exists(owner)
            || TerminatingOrDeleted(owner)
            || uid == owner
            || TryComp<TransformComponent>(uid, out var xform) && xform.ParentUid == owner)
            return;

        ReturnToOwner(uid, owner);
    }

    private void OnDropped(EntityUid uid, DarkRP14JobChangeItemComponent component, ref DroppedEvent args)
    {
        if (_tags.HasTag(uid, AllowDropTag))
            return;

        if (!_players.TryGetSessionById(component.OwnerUserId, out var ownerSession)
            || ownerSession.AttachedEntity is not { } owner
            || !Exists(owner)
            || TerminatingOrDeleted(owner))
            return;

        ReturnToOwner(uid, owner);
    }

    private void ReturnToOwner(EntityUid uid, EntityUid owner)
    {
        if (TryComp<MetaDataComponent>(uid, out var meta) && (meta.Flags & MetaDataFlags.InContainer) != 0)
            return;

        if (_inventory.TryGetSlotEntity(owner, "back", out var backpack)
            && backpack is { } backpackUid
            && TryComp<StorageComponent>(backpackUid, out var storage)
            && _storage.Insert(backpackUid, uid, out _, storageComp: storage, playSound: false))
            return;

        if (_inventory.TryEquip(owner, uid, "pocket1", silent: true)
            || _inventory.TryEquip(owner, uid, "pocket2", silent: true))
            return;

        _popup.PopupEntity(Loc.GetString("darkrp14-job-change-item-deleted", ("item", MetaData(uid).EntityName)), owner, owner);
        QueueDel(uid);
    }

    private void OnThrowItemAttempt(EntityUid uid, DarkRP14JobChangeItemComponent component, ref ThrowItemAttemptEvent args)
    {
        if (!_tags.HasTag(uid, AllowDropTag)
            && _players.TryGetSessionByEntity(args.User, out var session) && session.UserId == component.OwnerUserId)
            args.Cancelled = true;
    }
}
