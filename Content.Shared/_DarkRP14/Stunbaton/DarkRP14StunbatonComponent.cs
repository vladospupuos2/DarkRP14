// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Content.Shared.Actions;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkRP14.Stunbaton;

[RegisterComponent, NetworkedComponent]
public sealed partial class DarkRP14StunbatonComponent : Component
{
    [DataField]
    public StunbatonMode Mode = StunbatonMode.Stun;

    [DataField]
    public EntProtoId ModeAction = "ActionDarkRP14StunbatonMode";

    [DataField]
    public EntityUid? ModeActionEntity;

    public bool IsHeavyAttack;
}

[Serializable, NetSerializable]
public enum StunbatonMode : byte
{
    Stun,
    Arrest,
    Release,
}

[Serializable, NetSerializable]
public enum DarkRP14StunbatonVisuals : byte
{
    Mode,
}

[Serializable, NetSerializable]
public enum DarkRP14StunbatonVisualState : byte
{
    Stun,
    Arrest,
    Release,
}

public sealed partial class DarkRP14StunbatonModeActionEvent : InstantActionEvent;
