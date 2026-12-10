using Robust.Shared.Serialization;

namespace Content.Shared._NF.Bank.Events;

[Serializable, NetSerializable]
public sealed class BankDepositMessage : BoundUserInterfaceMessage
{
}
