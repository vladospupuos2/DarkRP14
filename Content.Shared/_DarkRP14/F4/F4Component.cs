// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Roles;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DarkRP14.F4;

[RegisterComponent, NetworkedComponent]
public sealed partial class F4Component : Component
{
    [DataField]
    public List<ProtoId<F4ShopListPrototype>> ShopLists = new();

    [DataField]
    public ProtoId<JobPrototype>? SelectedJob;

}
