// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Shared._DarkRP14.F4;

[Prototype]
public sealed partial class F4ShopListPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = string.Empty;

    [DataField]
    public LocId Name = string.Empty;

    [DataField]
    public LocId Description = string.Empty;

    [DataField]
    public List<EntProtoId> Entities = new();

    [DataField]
    public List<EntProtoId> Weapons = new();
}
