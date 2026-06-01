using System.Text.Json.Nodes;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Pages;

internal sealed partial class AddUserFormContent : FormContent
{
    private readonly UntappdRepository _repository;

    public AddUserFormContent(UntappdRepository repository)
    {
        _repository = repository;
        DataJson = "{}";
        TemplateJson = """
        {
          "type": "AdaptiveCard",
          "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
          "version": "1.5",
          "body": [
            { "type": "Input.Text", "id": "rssUrl", "label": "Untappd user RSS URL", "placeholder": "https://untappd.com/rss/user/username?key=...", "isRequired": true, "errorMessage": "Enter the user's Untappd RSS URL." },
            { "type": "Input.Text", "id": "username", "label": "Username (optional)", "placeholder": "Defaults to /rss/user/{username}" },
            { "type": "Input.Text", "id": "displayName", "label": "Display name (optional)" }
          ],
          "actions": [ { "type": "Action.Submit", "title": "Track user" } ]
        }
        """;
    }

    public override CommandResult SubmitForm(string inputs)
    {
        var formInput = JsonNode.Parse(inputs)?.AsObject();
        if (formInput is null) return Toast("Invalid form input.", keepOpen: true);

        var result = _repository.AddTrackedUser(
            formInput["rssUrl"]?.ToString() ?? string.Empty,
            formInput["username"]?.ToString(),
            formInput["displayName"]?.ToString());
        return result.Ok ? Toast(result.Message, keepOpen: false) : Toast(result.Message, keepOpen: true);
    }

    private static CommandResult Toast(string message, bool keepOpen) => CommandResult.ShowToast(new ToastArgs
    {
        Message = message,
        Result = keepOpen ? CommandResult.KeepOpen() : CommandResult.GoBack(),
    });
}
