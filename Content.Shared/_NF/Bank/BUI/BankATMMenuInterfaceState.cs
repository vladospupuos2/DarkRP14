using Robust.Shared.Serialization;

namespace Content.Shared._NF.Bank.BUI;

[NetSerializable, Serializable]
public sealed class BankATMMenuInterfaceState : BoundUserInterfaceState
{
    public int Balance;
    public bool Enabled;
    public int Deposit;

    public BankATMMenuInterfaceState(int balance, bool enabled, int deposit)
    {
        Balance = balance;
        Enabled = enabled;
        Deposit = deposit;
    }
}
