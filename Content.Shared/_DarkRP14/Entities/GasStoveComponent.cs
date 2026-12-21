using Robust.Shared.GameStates;
using Robust.Shared.Audio;

namespace Content.Shared._DarkRP14.Entities;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class GasStoveComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Enabled;

    [DataField]
    public SoundSpecifier TurnOnSound = new SoundPathSpecifier("/Audio/Items/Lighters/lighter1.ogg");

    [DataField]
    public SoundSpecifier TurnOffSound = new SoundPathSpecifier("/Audio/Items/Lighters/lighter_off.ogg");
}
