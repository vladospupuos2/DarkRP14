// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.CartridgeLoader;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._DarkRP14.F4;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class F4PdaCartridgeComponent : Component
{
    [DataField, AutoNetworkedField]
    public F4PdaCartridgeKind Kind;
}

public enum F4PdaCartridgeKind : byte
{
    Jobs,
    Entities,
    Weapons,
}

[Serializable, NetSerializable]
public sealed class F4PdaRequestStateMessage : CartridgeMessageEvent;

[Serializable, NetSerializable]
public sealed class F4PdaSelectJobMessage(string jobId) : CartridgeMessageEvent
{
    public string JobId = jobId;
}

[Serializable, NetSerializable]
public sealed class F4PdaSpawnItemMessage(string itemId) : CartridgeMessageEvent
{
    public string ItemId = itemId;
}
