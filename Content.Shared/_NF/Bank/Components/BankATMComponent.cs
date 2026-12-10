using Content.Shared.Containers.ItemSlots;
using Content.Shared.Stacks;
using Content.Shared.Whitelist;
using Robust.Shared.GameStates;

namespace Content.Shared._NF.Bank.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class BankATMComponent : Component
{
    [DataField]
    public string CashType = "Credit";

    public const string CashSlotId = "bank-ATM-cashSlot";

    [DataField]
    public ItemSlot CashSlot = new()
    {
        Whitelist = new EntityWhitelist { Components = new[] { "Cash" } },
    };
}
