// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Stack;
using Content.Shared._Goobstation.MoneyPrinter;
using Content.Shared._Goobstation.MoneyPrinter.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server._Goobstation.MoneyPrinter.Systems;

public sealed class MoneyPrinterSystem : EntitySystem
{
    private const double LevelModifier = 0.8;

    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly StackSystem _stack = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<MoneyPrinterComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<MoneyPrinterComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<MoneyPrinterComponent, MoneyPrinterCollectMessage>(OnCollect);
        SubscribeLocalEvent<MoneyPrinterComponent, BoundUIOpenedEvent>(OnUiOpened);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<MoneyPrinterComponent>();
        while (query.MoveNext(out var uid, out var printer))
        {
            if (_timing.CurTime < printer.NextPrint)
                continue;

            printer.StoredAmount = (int) Math.Min(int.MaxValue,
                (long) printer.StoredAmount + GetAmount(printer));
            printer.NextPrint = _timing.CurTime + GetSpeed(printer);
            Dirty(uid, printer);
            UpdateUi(uid, printer);
        }
    }

    private void OnMapInit(Entity<MoneyPrinterComponent> entity, ref MapInitEvent args)
    {
        entity.Comp.Level = Math.Max(1, entity.Comp.Level);
        entity.Comp.NextPrint = _timing.CurTime + GetSpeed(entity.Comp);
        Dirty(entity);
    }

    private void OnActivate(Entity<MoneyPrinterComponent> entity, ref ActivateInWorldEvent args)
    {
        if (!args.Complex)
            return;

        _ui.OpenUi(entity.Owner, MoneyPrinterUiKey.Key, args.User);
        UpdateUi(entity.Owner, entity.Comp);
        args.Handled = true;
    }

    private void OnUiOpened(Entity<MoneyPrinterComponent> entity, ref BoundUIOpenedEvent args)
    {
        UpdateUi(entity.Owner, entity.Comp);
    }

    private void OnCollect(Entity<MoneyPrinterComponent> entity, ref MoneyPrinterCollectMessage args)
    {
        var user = args.Actor;
        if (entity.Comp.StoredAmount <= 0 || !_hands.TryGetEmptyHand(user, out _))
            return;

        var cash = SpawnAtPosition(entity.Comp.CashPrototype, Transform(user).Coordinates);
        _stack.SetCount((cash, null), entity.Comp.StoredAmount);
        if (!_hands.TryPickupAnyHand(user, cash))
        {
            QueueDel(cash);
            return;
        }

        entity.Comp.StoredAmount = 0;
        Dirty(entity);
        UpdateUi(entity.Owner, entity.Comp);
    }

    private void UpdateUi(EntityUid uid, MoneyPrinterComponent component)
    {
        _ui.SetUiState(uid, MoneyPrinterUiKey.Key, new MoneyPrinterUiState(
            component.Level,
            component.StoredAmount,
            GetAmount(component),
            GetSpeed(component).TotalSeconds));
    }

    private static int GetAmount(MoneyPrinterComponent component)
    {
        var modifier = Math.Pow(LevelModifier, Math.Max(0, component.Level - 1));
        return Math.Max(1, (int) Math.Round(component.BaseAmount / modifier));
    }

    private static TimeSpan GetSpeed(MoneyPrinterComponent component)
    {
        var modifier = Math.Pow(LevelModifier, Math.Max(0, component.Level - 1));
        return TimeSpan.FromTicks(Math.Max(1, (long) (component.BaseSpeed.Ticks * modifier)));
    }
}
