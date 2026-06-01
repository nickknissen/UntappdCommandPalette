using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Services;

namespace UntappdCommandPalette.Commands;

internal sealed partial class PollFeedCommand : InvokableCommand
{
    private readonly UntappdSyncService _sync;
    private readonly long _feedId;
    private readonly string _name;

    public PollFeedCommand(UntappdSyncService sync, long feedId, string name)
    {
        _sync = sync;
        _feedId = feedId;
        _name = name;
        Icon = Icons.App;
    }

    public override string Name => _name;

    public override CommandResult Invoke()
    {
        try
        {
            var result = _sync.PollFeed(_feedId);
            return Toast(result.Message);
        }
        catch (Exception ex)
        {
            return Toast("Poll failed: " + ex.Message);
        }
    }

    private static CommandResult Toast(string message) => CommandResult.ShowToast(new ToastArgs
    {
        Message = message,
        Result = CommandResult.KeepOpen(),
    });
}
