// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._DarkRP14.F4;
using Robust.Shared.Prototypes;

namespace Content.Shared.Roles;

public sealed partial class JobPrototype
{
    [DataField]
    public List<ProtoId<F4ShopListPrototype>> F4ShopLists = new();
}
