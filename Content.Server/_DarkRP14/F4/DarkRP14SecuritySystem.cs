// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Actions;
using Content.Shared._DarkRP14.F4;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Robust.Server.Player;

namespace Content.Server._DarkRP14.F4;

public sealed class DarkRP14SecuritySystem : EntitySystem
{
    private const string HandcuffsPrototype = "Handcuffs";

    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DarkRP14SecurityComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<DarkRP14SecurityComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<DarkRP14SecurityComponent, DarkRP14SpawnHandcuffsActionEvent>(OnSpawnHandcuffs);
    }

    private void OnStartup(EntityUid uid, DarkRP14SecurityComponent component, ComponentStartup args)
    {
        _actions.AddAction(uid, ref component.HandcuffsActionEntity, component.HandcuffsAction);
    }

    private void OnShutdown(EntityUid uid, DarkRP14SecurityComponent component, ComponentShutdown args)
    {
        _actions.RemoveAction(uid, component.HandcuffsActionEntity);
        if (component.SpawnedHandcuffs is { } cuffs && Exists(cuffs))
            QueueDel(cuffs);
    }

    private void OnSpawnHandcuffs(EntityUid uid, DarkRP14SecurityComponent component, DarkRP14SpawnHandcuffsActionEvent args)
    {
        if (args.Handled || args.Performer != uid)
            return;

        if (!_players.TryGetSessionByEntity(uid, out var session))
            return;

        if (component.SpawnedHandcuffs is { } existing && Exists(existing))
            QueueDel(existing);

        var cuffs = Spawn(HandcuffsPrototype, Transform(uid).Coordinates);
        var jobItem = EnsureComp<DarkRP14JobChangeItemComponent>(cuffs);
        jobItem.OwnerUserId = session.UserId;
        component.SpawnedHandcuffs = cuffs;
        Dirty(uid, component);

        if (TryComp<HandsComponent>(uid, out var hands))
            _hands.TryPickupAnyHand(uid, cuffs, checkActionBlocker: false, handsComp: hands);

        _popup.PopupEntity(Loc.GetString("darkrp14-security-handcuffs-created"), uid, uid);
        args.Handled = true;
    }
}
