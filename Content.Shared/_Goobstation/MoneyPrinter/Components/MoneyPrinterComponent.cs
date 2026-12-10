// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Goobstation.MoneyPrinter.Components;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class MoneyPrinterComponent : Component
{
    [DataField]
    [AutoNetworkedField]
    public int Level = 1;

    [DataField]
    public int BaseAmount = 100;

    [DataField]
    public TimeSpan BaseSpeed = TimeSpan.FromSeconds(3);

    [DataField]
    public EntProtoId CashPrototype = "SpaceCash";

    [DataField]
    [AutoNetworkedField]
    public int StoredAmount;

    [DataField]
    [AutoNetworkedField]
    public TimeSpan NextPrint;
}
