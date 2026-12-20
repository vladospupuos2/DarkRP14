// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Actions;
using Content.Server.Flash;
using Content.Server.Popups;
using Content.Shared._DarkRP14.Stunbaton;
using Content.Shared.Cuffs;
using Content.Shared.Cuffs.Components;
using Content.Shared.Actions;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Flash;
using Content.Shared.Popups;
using Content.Shared.Weapons.Melee.Events;
using Robust.Server.GameObjects;
using Robust.Shared.Random;

namespace Content.Server._DarkRP14.Stunbaton;

public sealed class DarkRP14StunbatonSystem : EntitySystem
{
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly FlashSystem _flash = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedCuffableSystem _cuffable = default!;

    private const string ArrestMarkerPrototype = "DarkRP14_MarkerArest";
    private const string SpawnMarkerPrototype = "DarkRP14_MarkerSpawn";
    private static readonly TimeSpan FlashDuration = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan StunDuration = TimeSpan.FromSeconds(3);

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DarkRP14StunbatonComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<DarkRP14StunbatonComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<DarkRP14StunbatonComponent, GetItemActionsEvent>(OnGetItemActions);
        SubscribeLocalEvent<DarkRP14StunbatonComponent, DarkRP14StunbatonModeActionEvent>(OnModeAction);
        SubscribeLocalEvent<DarkRP14StunbatonComponent, AttemptMeleeEvent>(OnAttemptMelee);
        SubscribeLocalEvent<DarkRP14StunbatonComponent, MeleeHitEvent>(OnMeleeHit);
    }

    private void OnMapInit(Entity<DarkRP14StunbatonComponent> ent, ref MapInitEvent args)
    {
        _actions.AddAction(ent.Owner, ref ent.Comp.ModeActionEntity, ent.Comp.ModeAction);
        UpdateVisuals(ent);
    }

    private void OnShutdown(Entity<DarkRP14StunbatonComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Owner, ent.Comp.ModeActionEntity);
    }

    private void OnGetItemActions(Entity<DarkRP14StunbatonComponent> ent, ref GetItemActionsEvent args)
    {
        args.AddAction(ent.Comp.ModeActionEntity);
    }

    private void OnModeAction(Entity<DarkRP14StunbatonComponent> ent, ref DarkRP14StunbatonModeActionEvent args)
    {
        if (args.Handled)
            return;

        ent.Comp.Mode = ent.Comp.Mode switch
        {
            StunbatonMode.Stun => StunbatonMode.Arrest,
            StunbatonMode.Arrest => StunbatonMode.Release,
            _ => StunbatonMode.Stun,
        };

        Dirty(ent);
        UpdateVisuals(ent);
        _popup.PopupEntity(Loc.GetString("darkrp14-stunbaton-mode-" + ent.Comp.Mode.ToString().ToLowerInvariant()), ent.Owner, args.Performer);
        args.Handled = true;
    }

    private void OnAttemptMelee(Entity<DarkRP14StunbatonComponent> ent, ref AttemptMeleeEvent args)
    {
        ent.Comp.IsHeavyAttack = args.IsHeavyAttack;
    }

    private void OnMeleeHit(Entity<DarkRP14StunbatonComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.HitEntities.Count == 0)
            return;

        if (ent.Comp.Mode == StunbatonMode.Release)
        {
            var marker = FindMarker(SpawnMarkerPrototype);
            if (marker == null)
                return;

            var markerCoordinates = Transform(marker.Value).Coordinates;
            foreach (var target in args.HitEntities)
            {
                if (!HasComp<DarkRP14ArrestableComponent>(target))
                    continue;

                if (!TryComp<CuffableComponent>(target, out var cuffable) || !_cuffable.IsCuffed((target, cuffable)))
                    continue;

                _transform.SetCoordinates(target, markerCoordinates);
                if (_cuffable.TryGetLastCuff((target, cuffable), out var cuffs))
                    _cuffable.Uncuff(target, args.User, cuffs.Value, cuffable);
            }

            return;
        }

        if (ent.Comp.Mode == StunbatonMode.Arrest)
        {
            var marker = FindArrestMarker();
            if (marker == null)
                return;

            var markerCoordinates = Transform(marker.Value).Coordinates;
            foreach (var target in args.HitEntities)
            {
                if (!HasComp<DarkRP14ArrestableComponent>(target))
                    continue;

                if (!TryComp<CuffableComponent>(target, out var cuffable) || !_cuffable.IsCuffed((target, cuffable)))
                {
                    _popup.PopupEntity(Loc.GetString("darkrp14-stunbaton-arrest-requires-cuffs"), args.User, args.User);
                    continue;
                }

                _transform.SetCoordinates(target, markerCoordinates);
            }

            return;
        }

        foreach (var target in args.HitEntities)
        {
            _flash.Flash(target, args.User, ent.Owner, FlashDuration, 1f, stunDuration: StunDuration);

            if (ent.Comp.IsHeavyAttack)
                _damageable.TryChangeDamage(target, new DamageSpecifier { DamageDict = { ["Blunt"] = 10 } }, origin: args.User);
        }
    }

    private EntityUid? FindMarker(string prototypeId)
    {
        var markers = new List<EntityUid>();
        var query = EntityQueryEnumerator<MetaDataComponent, TransformComponent>();

        while (query.MoveNext(out var uid, out var metadata, out _))
        {
            if (metadata.EntityPrototype?.ID == prototypeId)
                markers.Add(uid);
        }

        if (markers.Count == 0)
        {
            Logger.Warning($"[DarkRP14StunbatonSystem] Не найден ни один маркер '{prototypeId}'.");
            return null;
        }

        return markers[_random.Next(markers.Count)];
    }

    private EntityUid? FindArrestMarker()
    {
        return FindMarker(ArrestMarkerPrototype);
    }

    private void UpdateVisuals(Entity<DarkRP14StunbatonComponent> ent)
    {
        var state = ent.Comp.Mode switch
        {
            StunbatonMode.Stun => DarkRP14StunbatonVisualState.Stun,
            StunbatonMode.Arrest => DarkRP14StunbatonVisualState.Arrest,
            _ => DarkRP14StunbatonVisualState.Release,
        };

        _appearance.SetData(ent.Owner, DarkRP14StunbatonVisuals.Mode, state);
    }
}
