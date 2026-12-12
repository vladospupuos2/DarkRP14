// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Player;

namespace Content.Server._DarkRP14.F4;

[RegisterComponent]
public sealed partial class F4PurchasedComponent : Component
{
    public ICommonSession OwnerSession = default!;
    public string ProductId = string.Empty;
    public bool Weapon;
}
