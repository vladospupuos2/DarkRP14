using Robust.Shared.Serialization;

namespace Content.Shared._NF.Bank.Events;

[Serializable, NetSerializable]
public sealed class BankWithdrawMessage : BoundUserInterfaceMessage
{
    public int Amount;

    public BankWithdrawMessage(int amount)
    {
        Amount = amount;
    }
}
