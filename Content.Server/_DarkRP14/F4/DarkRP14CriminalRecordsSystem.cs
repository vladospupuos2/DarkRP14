// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.CartridgeLoader;
using Content.Server.CartridgeLoader.Cartridges;
using Content.Shared.Access.Systems;
using Content.Shared.CartridgeLoader;
using Content.Shared.Inventory;
using Content.Shared.PDA;
using Robust.Shared.Player;

namespace Content.Server._DarkRP14.F4;

public sealed class DarkRP14CriminalRecordsSystem : EntitySystem
{
    private const string CriminalRecordsCartridge = "WantedListCartridge";

    private static readonly HashSet<string> AllowedJobs = new(StringComparer.Ordinal)
    {
        "SecurityOfficer",
        "HeadOfSecurity",
        "Warden",
        "Detective",
    };

    [Dependency] private readonly CartridgeLoaderSystem _cartridges = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly SharedIdCardSystem _idCards = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
    }

    public void SyncForJob(EntityUid owner, string? jobId)
    {
        if (!_inventory.TryGetSlotEntity(owner, "id", out var pdaUid)
            || pdaUid is not { } pda
            || !TryComp<CartridgeLoaderComponent>(pda, out var loader))
            return;

        var shouldHaveRecords = jobId != null && AllowedJobs.Contains(jobId);
        if (shouldHaveRecords)
        {
            if (!_cartridges.HasProgram<WantedListCartridgeComponent>(pda, installedOnly: true))
                _cartridges.InstallProgram(pda, CriminalRecordsCartridge, deinstallable: false, loader);
            return;
        }

        if (_cartridges.TryGetProgram<WantedListCartridgeComponent>(pda, out var programUid, installedOnly: true, loader: loader)
            && programUid is { } installedProgram)
            _cartridges.UninstallProgram(pda, installedProgram, loader);
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        if (!TryGetJobId(args.Entity, out var jobId))
            return;

        SyncForJob(args.Entity, jobId);
    }

    private bool TryGetJobId(EntityUid owner, out string? jobId)
    {
        jobId = null;
        if (!_inventory.TryGetSlotEntity(owner, "id", out var pdaUid)
            || pdaUid is not { } pda
            || !TryComp<PdaComponent>(pda, out var pdaComp)
            || pdaComp.ContainedId is not { } idUid
            || !_idCards.TryGetIdCard(idUid, out var idCard)
            || idCard.Comp.JobPrototype is not { } jobProto)
            return false;

        jobId = jobProto;
        return true;
    }
}
