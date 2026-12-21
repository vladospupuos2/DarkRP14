using Content.Shared._DarkRP14.Entities;
using Content.Shared.Interaction;
using Content.Shared.Temperature.Components;
using Content.Shared.Toggleable;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Content.Shared.Audio;

namespace Content.Server._DarkRP14.Systems;

public sealed class GasStoveSystem : EntitySystem
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly PointLightSystem _lights = default!;
    [Dependency] private readonly AppearanceSystem _appearance = default!;

    [Dependency] private SharedAmbientSoundSystem _ambient = default!;
    private readonly SoundSpecifier _onSound = new SoundPathSpecifier("/Audio/Items/Lighters/lighter1.ogg");
    private readonly SoundSpecifier _offSound = new SoundPathSpecifier("/Audio/Items/Lighters/lighter_off.ogg");

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GasStoveComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<GasStoveComponent, MapInitEvent>(OnMapInit);
    }

    private void OnMapInit(Entity<GasStoveComponent> entity, ref MapInitEvent args)
    {
        UpdateState(entity);
    }

    private void OnActivate(Entity<GasStoveComponent> entity, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;
        entity.Comp.Enabled = !entity.Comp.Enabled;
        _ambient.SetAmbience(entity.Owner, entity.Comp.Enabled);
        Dirty(entity.Owner, entity.Comp);
        UpdateState(entity);
        _audio.PlayPvs(entity.Comp.Enabled ? _onSound : _offSound, entity.Owner);
        args.Handled = true;
        
    }

    private void UpdateState(Entity<GasStoveComponent> entity)
    {
        if (entity.Comp.Enabled)
            EnsureComp<AlwaysHotComponent>(entity);
        else
            RemComp<AlwaysHotComponent>(entity);

        if (TryComp<PointLightComponent>(entity, out var light))
            _lights.SetEnabled(entity.Owner, entity.Comp.Enabled, light);

        if (TryComp<AppearanceComponent>(entity, out var appearance))
            _appearance.SetData(entity.Owner, ToggleableVisuals.Enabled, entity.Comp.Enabled, appearance);
    }
}
