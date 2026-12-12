// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._DarkRP14.F4;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._DarkRP14.F4;

[UsedImplicitly]
public sealed class F4BoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private readonly ISawmill _sawmill = IoCManager.Resolve<ILogManager>().GetSawmill("darkrp14.f4");
    private F4Menu? _menu;

    protected override void Open()
    {
        _sawmill.Info("F4 client UI opened for owner {Owner} and key {Key}.", Owner, UiKey);
        base.Open();
        _menu = this.CreateWindow<F4Menu>();
        _menu.OnSelectJob += id => SendMessage(new F4SelectJobMessage(id));
        _menu.OnSpawnEntity += id => SendMessage(new F4SpawnEntityMessage(id, false));
        _menu.OnSpawnWeapon += id => SendMessage(new F4SpawnEntityMessage(id, true));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        _sawmill.Info("F4 client UI state received: {StateType}.", state.GetType().Name);
        base.UpdateState(state);
        if (state is F4UiState f4State)
        {
            _sawmill.Info("F4 client state contents: departments={Departments}, shops={Shops}, entities={Entities}, weapons={Weapons}, job={Job}.",
                f4State.Departments.Count, f4State.Shops.Count, f4State.Entities.Count, f4State.Weapons.Count, f4State.CurrentJob);
            _menu?.UpdateState(f4State);
        }
        else
        {
            _sawmill.Error("F4 client received unexpected state type {StateType}.", state.GetType().FullName);
        }
    }
}
