// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;

namespace Content.Server._DarkRP14.Doors;

[RegisterComponent]
public sealed partial class DarkRP14DoorRamComponent : Component
{
    [DataField]
    public SoundSpecifier HitSound = new SoundPathSpecifier("/Audio/Effects/metal_crunch.ogg");

    [DataField]
    public TimeSpan UnlockDuration = TimeSpan.FromSeconds(15);
}
