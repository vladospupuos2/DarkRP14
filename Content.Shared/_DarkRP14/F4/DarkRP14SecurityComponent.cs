// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._DarkRP14.F4;

[RegisterComponent, NetworkedComponent]
public sealed partial class DarkRP14SecurityComponent : Component
{
    [DataField]
    public EntProtoId HandcuffsAction = "ActionDarkRP14SpawnHandcuffs";

    [DataField]
    public EntityUid? HandcuffsActionEntity;

    [DataField]
    public EntityUid? SpawnedHandcuffs;
}

public sealed partial class DarkRP14SpawnHandcuffsActionEvent : InstantActionEvent;
