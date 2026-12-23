// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Client.UserInterface.Fragments;
using Content.Shared._DarkRP14.F4;
using Content.Shared.CartridgeLoader;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._DarkRP14.F4;

public sealed partial class F4PdaUi : UIFragment
{
    private F4PdaContent? _content;
    private F4PdaCartridgeKind _kind;
    private BoundUserInterface? _userInterface;

    public override Control GetUIFragmentRoot() => _content!;

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        _userInterface = userInterface;
        if (fragmentOwner is { } owner
            && IoCManager.Resolve<IEntityManager>().TryGetComponent<F4PdaCartridgeComponent>(owner, out var component))
            _kind = component.Kind;
        _content = new F4PdaContent(_kind);
        _content.SelectJob += id => Send(new F4PdaSelectJobMessage(id));
        _content.SpawnItem += id => Send(new F4PdaSpawnItemMessage(id));
        Send(new F4PdaRequestStateMessage());
    }

    private void Send(CartridgeMessageEvent message)
    {
        if (_userInterface != null)
            _userInterface.SendMessage(new CartridgeUiMessage(message));
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is F4UiState f4State)
            _content?.UpdateState(f4State);
    }
}

internal sealed class F4PdaContent : BoxContainer
{
    private readonly F4PdaCartridgeKind _kind;
    private readonly BoxContainer _list;
    private readonly LineEdit _search;
    private readonly Label _job;
    private F4UiState? _state;

    public event Action<string>? SelectJob;
    public event Action<string>? SpawnItem;

    public F4PdaContent(F4PdaCartridgeKind kind)
    {
        _kind = kind;
        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        VerticalExpand = true;
        MinSize = new(400, 360);

        _job = new Label { Margin = new(8, 6, 8, 0) };
        AddChild(_job);
        _search = new LineEdit { Margin = new(8, 4, 8, 4), PlaceHolder = Loc.GetString("darkrp14-f4-search") };
        _search.OnTextChanged += _ => Rebuild();
        AddChild(_search);
        var scroll = new ScrollContainer { HorizontalExpand = true, VerticalExpand = true, HScrollEnabled = false };
        _list = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalExpand = true, Margin = new(8, 0, 8, 8) };
        scroll.AddChild(_list);
        AddChild(scroll);
    }

    public void UpdateState(F4UiState state)
    {
        _state = state;
        _job.Text = string.IsNullOrEmpty(state.CurrentJob) ? Loc.GetString("darkrp14-f4-job-none") : Loc.GetString("darkrp14-f4-current-job", ("job", state.CurrentJob));
        Rebuild();
    }

    private void Rebuild()
    {
        _list.RemoveAllChildren();
        if (_state == null)
            return;

        if (_kind == F4PdaCartridgeKind.Jobs)
        {
            foreach (var department in _state.Departments)
            {
                var jobs = department.Jobs.Where(job => Matches(job.Name, job.Description, department.Name)).ToList();
                if (jobs.Count == 0)
                    continue;

                _list.AddChild(new Label { Text = department.Name, Margin = new(0, 8, 0, 2) });
                foreach (var job in jobs)
                {
                    var button = new Button { Text = job.Name, HorizontalExpand = true, MinHeight = 38 };
                    button.OnPressed += _ => SelectJob?.Invoke(job.Id);
                    _list.AddChild(button);
                }
            }

            return;
        }

        var items = _kind == F4PdaCartridgeKind.Entities ? _state.Entities : _state.Weapons;
        var grid = new GridContainer { Columns = 5, HorizontalExpand = true, HSeparationOverride = 5, VSeparationOverride = 5 };
        foreach (var item in items.Where(item => Matches(item.Name, item.Description)))
        {
            var button = new Button { SetSize = new Vector2(78, 92), ToolTip = item.Description };
            var content = new BoxContainer { Orientation = LayoutOrientation.Vertical, HorizontalAlignment = HAlignment.Center };
            var icon = new EntityPrototypeView { SetSize = new Vector2(54, 54), Stretch = SpriteView.StretchMode.Fit };
            icon.SetPrototype(new EntProtoId(item.Id));
            content.AddChild(icon);
            content.AddChild(new Label { Text = item.Name, HorizontalAlignment = HAlignment.Center });
            button.AddChild(content);
            var id = item.Id;
            button.OnPressed += _ => SpawnItem?.Invoke(id);
            grid.AddChild(button);
        }

        _list.AddChild(grid);
    }

    private bool Matches(params string[] values)
    {
        var search = _search.Text.Trim();
        return search.Length == 0 || values.Any(value => value.Contains(search, StringComparison.CurrentCultureIgnoreCase));
    }
}
