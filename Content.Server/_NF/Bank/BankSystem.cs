using System.Threading.Tasks;
using Content.Server.Hands.Systems;
using Content.Server.Preferences.Managers;
using Content.Server.Stack;
using Content.Shared._NF.Bank;
using Content.Shared._NF.Bank.BUI;
using Content.Shared._NF.Bank.Components;
using Content.Shared._NF.Bank.Events;
using Content.Shared.GameTicking;
using Content.Shared.Preferences;
using Content.Shared.Stacks;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NF.Bank;

public sealed class BankSystem : SharedBankSystem
{
    [Dependency] private readonly IServerPreferencesManager _preferences = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly StackSystem _stacks = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;
    private readonly HashSet<NetUserId> _pendingTransactions = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BankAccountComponent, ComponentInit>(OnAccountInit);
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnSpawnComplete);
        SubscribeLocalEvent<BankATMComponent, BankWithdrawMessage>(OnWithdraw);
        SubscribeLocalEvent<BankATMComponent, BankDepositMessage>(OnDeposit);
        SubscribeLocalEvent<BankATMComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<BankATMComponent, EntInsertedIntoContainerMessage>(OnCashChanged);
        SubscribeLocalEvent<BankATMComponent, EntRemovedFromContainerMessage>(OnCashChanged);
        SubscribeLocalEvent<BankATMComponent, ActivatableUIOpenAttemptEvent>(OnOpenAttempt);
    }

    public async Task<bool> TryBankWithdraw(EntityUid mob, int amount)
    {
        if (amount <= 0 || !TryGetSessionAndProfile(mob, out var session, out var profile, out var slot) ||
            profile.BankBalance < amount || !_pendingTransactions.Add(session.UserId))
            return false;

        try
        {
            return await ApplyBalance(session, profile, slot, profile.BankBalance - amount);
        }
        finally
        {
            _pendingTransactions.Remove(session.UserId);
        }
    }

    public async Task<bool> TryBankDeposit(EntityUid mob, int amount)
    {
        if (amount <= 0 || !TryGetSessionAndProfile(mob, out var session, out var profile, out var slot) ||
            profile.BankBalance > int.MaxValue - amount || !_pendingTransactions.Add(session.UserId))
            return false;

        try
        {
            return await ApplyBalance(session, profile, slot, profile.BankBalance + amount);
        }
        finally
        {
            _pendingTransactions.Remove(session.UserId);
        }
    }

    public bool TryGetBalance(EntityUid mob, out int balance)
    {
        balance = 0;
        if (!_players.TryGetSessionByEntity(mob, out var session) ||
            !_preferences.TryGetCachedPreferences(session.UserId, out var prefs) ||
            prefs.SelectedCharacter is not HumanoidCharacterProfile profile)
            return false;

        balance = profile.BankBalance;
        return true;
    }

    private bool TryGetSessionAndProfile(EntityUid mob, out ICommonSession session, out HumanoidCharacterProfile profile, out int slot)
    {
        session = default!;
        profile = default!;
        slot = -1;
        if (!_players.TryGetSessionByEntity(mob, out var foundSession) || foundSession is null ||
            !_preferences.TryGetCachedPreferences(foundSession.UserId, out var prefs) ||
            prefs.SelectedCharacter is not HumanoidCharacterProfile selected)
            return false;

        session = foundSession;
        profile = selected;
        slot = prefs.SelectedCharacterIndex;
        return slot >= 0;
    }

    private async Task<bool> ApplyBalance(ICommonSession session, HumanoidCharacterProfile profile, int slot, int balance)
    {
        await _preferences.SetBankBalance(session.UserId, slot, balance);
        if (TryComp<BankAccountComponent>(session.AttachedEntity, out var account))
        {
            account.Balance = balance;
            Dirty(session.AttachedEntity.Value, account);
        }
        return true;
    }

    private void OnSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (TryComp<BankAccountComponent>(args.Mob, out var account))
        {
            account.Balance = args.Profile.BankBalance;
            Dirty(args.Mob, account);
        }
    }

    private void OnAccountInit(EntityUid uid, BankAccountComponent component, ComponentInit args)
    {
        UpdateAccount(uid, component);
    }

    private void UpdateAccount(EntityUid uid, BankAccountComponent component)
    {
        component.Balance = TryGetBalance(uid, out var balance) ? balance : 0;
        Dirty(uid, component);
    }

    private void OnOpenAttempt(EntityUid uid, BankATMComponent component, ActivatableUIOpenAttemptEvent args)
    {
        if (!TryGetBalance(args.User, out _))
            args.Cancel();
    }

    private async void OnWithdraw(EntityUid uid, BankATMComponent component, BankWithdrawMessage args)
    {
        var player = args.Actor;
        if (player is not { Valid: true } || !TryGetBalance(player, out var balance))
            return;

        var deposit = GetInsertedAmount(component);
        if (!await TryBankWithdraw(player, args.Amount))
        {
            _ui.SetUiState(uid, args.UiKey, new BankATMMenuInterfaceState(balance, true, deposit));
            return;
        }

        var stack = _stacks.SpawnAtPosition(args.Amount, _prototypes.Index<StackPrototype>(component.CashType), Transform(player).Coordinates);
        _hands.TryPickupAnyHand(player, stack);
        _ui.SetUiState(uid, args.UiKey, new BankATMMenuInterfaceState(balance - args.Amount, true, deposit));
    }

    private async void OnDeposit(EntityUid uid, BankATMComponent component, BankDepositMessage args)
    {
        var player = args.Actor;
        if (player is not { Valid: true } || !TryGetBalance(player, out var balance) ||
            component.CashSlot.ContainerSlot is not BaseContainer cashSlot ||
            component.CashSlot.ContainerSlot.ContainedEntity is not { } cash ||
            !TryComp<StackComponent>(cash, out var stack) || stack.StackTypeId != component.CashType || stack.Count <= 0)
            return;

        var amount = stack.Count;
        if (!await TryBankDeposit(player, amount))
            return;

        _containers.CleanContainer(cashSlot);
        _ui.SetUiState(uid, args.UiKey, new BankATMMenuInterfaceState(balance + amount, true, 0));
    }

    private void OnUiOpened(EntityUid uid, BankATMComponent component, BoundUIOpenedEvent args)
    {
        var balance = TryGetBalance(args.Actor, out var value) ? value : 0;
        _ui.SetUiState(uid, args.UiKey, new BankATMMenuInterfaceState(balance, balance >= 0, GetInsertedAmount(component)));
    }

    private void OnCashChanged(EntityUid uid, BankATMComponent component, ContainerModifiedMessage args)
    {
        if (!TryComp<ActivatableUIComponent>(uid, out var uiComponent) || uiComponent.Key is null)
            return;

        foreach (var actor in _ui.GetActors(uid, uiComponent.Key))
        {
            var balance = TryGetBalance(actor, out var value) ? value : 0;
            _ui.SetUiState(uid, uiComponent.Key, new BankATMMenuInterfaceState(balance, balance >= 0, GetInsertedAmount(component)));
        }
    }

    private int GetInsertedAmount(BankATMComponent component)
    {
        var cash = component.CashSlot.ContainerSlot?.ContainedEntity;
        if (cash is null)
            return 0;

        return TryComp<StackComponent>(cash, out var stack) && stack.StackTypeId == component.CashType
            ? stack.Count
            : -1;
    }
}
