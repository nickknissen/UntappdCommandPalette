using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Commands;

internal sealed partial class PollDueFeedsCommand : InvokableCommand
{
    private readonly UntappdSyncService _sync;
    private readonly string? _ownerType;
    private readonly string _name;

    public PollDueFeedsCommand(UntappdSyncService sync, string? ownerType, string name)
    {
        _sync = sync;
        _ownerType = ownerType;
        _name = name;
        Icon = Icons.App;
    }

    public override string Name => _name;

    public override CommandResult Invoke()
    {
        try
        {
            var result = _sync.PollDueFeeds(_ownerType);
            return CommandResult.ShowToast(new ToastArgs { Message = result.Message, Result = CommandResult.KeepOpen() });
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast(new ToastArgs { Message = "Poll failed: " + ex.Message, Result = CommandResult.KeepOpen() });
        }
    }
}
