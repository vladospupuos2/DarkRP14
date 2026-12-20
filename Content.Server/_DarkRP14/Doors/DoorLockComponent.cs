// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Player;

namespace Content.Server._DarkRP14.Doors;

[RegisterComponent]
public sealed partial class DoorLockComponent : Component
{
    public ICommonSession? OwnerSession;
    public bool Locked;
    public TimeSpan? ForcedOpenUntil;
}
