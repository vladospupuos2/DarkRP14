// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Doors.Systems;
using Content.Shared.Doors.Components;
using Content.Shared.Doors;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Server.Player;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._DarkRP14.Doors;

public sealed class DoorLockSystem : EntitySystem
{
    [Dependency] private readonly DoorSystem _doors = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DoorLockComponent, GetVerbsEvent<Verb>>(OnGetVerbs);
        SubscribeLocalEvent<DoorLockComponent, BeforeDoorOpenedEvent>(OnBeforeDoorOpened);
        SubscribeLocalEvent<DoorLockComponent, InteractUsingEvent>(OnInteractUsing);
    }

    private void OnGetVerbs(EntityUid uid, DoorLockComponent component, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !_players.TryGetSessionByEntity(args.User, out var session))
            return;

        if (component.OwnerSession == null)
        {
            args.Verbs.Add(new Verb
            {
                Text = Loc.GetString("darkrp14-door-claim-verb"),
                Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/lock.svg.192dpi.png")),
                Act = () => ClaimDoor(uid, component, session),
            });
            return;
        }

        if (component.OwnerSession != session)
            return;

        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("darkrp14-door-release-verb"),
            Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/unlock.svg.192dpi.png")),
            Act = () => ReleaseDoor(uid, component, session),
        });
    }

    private void ClaimDoor(EntityUid uid, DoorLockComponent component, ICommonSession session)
    {
        if (component.OwnerSession != null)
            return;

        component.OwnerSession = session;
        component.Locked = false;
        Log.Info($"{session.Name} claimed door {ToPrettyString(uid)}.");
    }

    private void ReleaseDoor(EntityUid uid, DoorLockComponent component, ICommonSession session)
    {
        if (component.OwnerSession != session)
            return;

        component.OwnerSession = null;
        component.Locked = false;
        Log.Info($"{session.Name} released door {ToPrettyString(uid)}.");
    }

    private void OnBeforeDoorOpened(EntityUid uid, DoorLockComponent component, BeforeDoorOpenedEvent args)
    {
        if (component.Locked)
            args.Cancel();
    }

    private void OnInteractUsing(EntityUid uid, DoorLockComponent component, InteractUsingEvent args)
    {
        if (!HasComp<DoorKeyComponent>(args.Used)
            || component.OwnerSession == null
            || !_players.TryGetSessionByEntity(args.User, out var session)
            || component.OwnerSession != session
            || !TryComp<DoorComponent>(uid, out var door))
            return;

        args.Handled = true;
        if (!component.Locked)
        {
            component.Locked = true;
            if (door.State != DoorState.Closed)
                _doors.StartClosing(uid, door, args.User);

            if (door.State is DoorState.Closed or DoorState.Closing)
                _popup.PopupEntity(Loc.GetString("darkrp14-door-popup-closed"), uid, args.User);

            Log.Info($"{session.Name} locked door {ToPrettyString(uid)} with a key.");
            return;
        }

        if (door.State != DoorState.Closed)
            return;

        component.Locked = false;
        if (_doors.TryOpen(uid, door, args.User))
            _popup.PopupEntity(Loc.GetString("darkrp14-door-popup-opened"), uid, args.User);
        else
            component.Locked = true;

        Log.Info($"{session.Name} unlocked door {ToPrettyString(uid)} with a key.");
    }
}
