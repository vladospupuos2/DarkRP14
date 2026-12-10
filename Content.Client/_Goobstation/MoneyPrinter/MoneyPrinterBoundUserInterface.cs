// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Goobstation.MoneyPrinter;
using Robust.Client.UserInterface;

namespace Content.Client._Goobstation.MoneyPrinter;

public sealed class MoneyPrinterBoundUserInterface : BoundUserInterface
{
    private MoneyPrinterWindow? _window;

    public MoneyPrinterBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<MoneyPrinterWindow>();
        _window.CollectPressed += () => SendMessage(new MoneyPrinterCollectMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is MoneyPrinterUiState printerState)
            _window?.UpdateState(printerState);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _window?.Dispose();
    }
}
