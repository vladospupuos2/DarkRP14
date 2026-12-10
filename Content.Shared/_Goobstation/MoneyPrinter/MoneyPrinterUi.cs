// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Shared._Goobstation.MoneyPrinter;

[Serializable, NetSerializable]
public enum MoneyPrinterUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public sealed class MoneyPrinterCollectMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class MoneyPrinterUpgradeMessage : BoundUserInterfaceMessage
{
}

[Serializable, NetSerializable]
public sealed class MoneyPrinterUiState : BoundUserInterfaceState
{
    public int Level;
    public int StoredAmount;
    public int AmountPerCycle;
    public double SpeedSeconds;

    public MoneyPrinterUiState(int level, int storedAmount, int amountPerCycle, double speedSeconds)
    {
        Level = level;
        StoredAmount = storedAmount;
        AmountPerCycle = amountPerCycle;
        SpeedSeconds = speedSeconds;
    }
}
