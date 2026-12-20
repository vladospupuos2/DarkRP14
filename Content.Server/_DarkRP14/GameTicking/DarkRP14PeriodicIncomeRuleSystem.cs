// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.ServerCurrency;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking.Rules;
using Content.Shared.GameTicking.Components;
using Robust.Server.Player;

namespace Content.Server._DarkRP14.GameTicking;

public sealed class DarkRP14PeriodicIncomeRuleSystem : GameRuleSystem<DarkRP14PeriodicIncomeRuleComponent>
{
    [Dependency] private readonly ICommonCurrencyManager _currency = default!;
    [Dependency] private readonly IPlayerManager _players = default!;
    [Dependency] private readonly IChatManager _chat = default!;

    protected override void Started(EntityUid uid, DarkRP14PeriodicIncomeRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);
        component.TimeUntilPayout = component.Interval;
    }

    protected override void ActiveTick(EntityUid uid, DarkRP14PeriodicIncomeRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        component.TimeUntilPayout -= TimeSpan.FromSeconds(frameTime);
        if (component.TimeUntilPayout > TimeSpan.Zero)
            return;

        component.TimeUntilPayout = component.Interval;
        foreach (var session in _players.Sessions)
        {
            _currency.AddCurrency(session.UserId, component.Amount);
        }

        _chat.DispatchServerAnnouncement(Loc.GetString("darkrp14-periodic-income-announcement",
            ("amount", _currency.Stringify(component.Amount))));
    }
}
