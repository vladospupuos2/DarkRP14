using Robust.Shared.GameStates;

namespace Content.Shared._NF.Bank.Components;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
[Access(typeof(SharedBankSystem))]
public sealed partial class BankAccountComponent : Component
{
    [DataField]
    [AutoNetworkedField]
    public int Balance;
}
