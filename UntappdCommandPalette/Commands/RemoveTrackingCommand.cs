using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Commands;

internal sealed partial class RemoveTrackingCommand : InvokableCommand
{
    private readonly UntappdRepository _repository;
    private readonly string _targetType;
    private readonly long _targetId;
    private readonly string _targetName;

    public RemoveTrackingCommand(UntappdRepository repository, string targetType, long targetId, string targetName)
    {
        _repository = repository;
        _targetType = targetType;
        _targetId = targetId;
        _targetName = targetName;
        Icon = Icons.App;
    }

    public override string Name => "Remove Tracking";

    public override CommandResult Invoke()
    {
        try
        {
            _repository.RemoveTracking(_targetType, _targetId);
            return CommandResult.ShowToast(new ToastArgs
            {
                Message = $"Stopped tracking {_targetName}. History is preserved.",
                Result = CommandResult.KeepOpen(),
            });
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast(new ToastArgs
            {
                Message = "Remove tracking failed: " + ex.Message,
                Result = CommandResult.KeepOpen(),
            });
        }
    }
}
