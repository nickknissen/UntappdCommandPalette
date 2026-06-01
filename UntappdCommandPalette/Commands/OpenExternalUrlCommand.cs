using System;
using System.Diagnostics;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace UntappdCommandPalette.Commands;

internal sealed partial class OpenExternalUrlCommand : InvokableCommand
{
    private readonly string _url;
    private readonly string _name;

    public OpenExternalUrlCommand(string url, string name)
    {
        _url = url;
        _name = name;
        Icon = Icons.App;
    }

    public override string Name => _name;

    public override CommandResult Invoke()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _url,
                UseShellExecute = true,
                CreateNoWindow = true,
            });
            return CommandResult.Dismiss();
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast(new ToastArgs
            {
                Message = "Couldn't open URL: " + ex.Message,
                Result = CommandResult.KeepOpen(),
            });
        }
    }
}
