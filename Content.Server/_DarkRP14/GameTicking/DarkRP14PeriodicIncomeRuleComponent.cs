// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._DarkRP14.GameTicking;

[RegisterComponent]
public sealed partial class DarkRP14PeriodicIncomeRuleComponent : Component
{
    [DataField]
    public TimeSpan Interval = TimeSpan.FromMinutes(10);

    [DataField]
    public int Amount = 1000;

    [ViewVariables]
    public TimeSpan TimeUntilPayout;
}
