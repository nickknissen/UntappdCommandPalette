using System.Text.Json.Nodes;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Pages;

internal sealed partial class AddVenueFormContent : FormContent
{
    private readonly UntappdRepository _repository;

    public AddVenueFormContent(UntappdRepository repository)
    {
        _repository = repository;
        DataJson = "{}";
        TemplateJson = """
        {
          "type": "AdaptiveCard",
          "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
          "version": "1.5",
          "body": [
            { "type": "Input.Text", "id": "url", "label": "Untappd venue URL", "placeholder": "https://untappd.com/v/name/123456", "isRequired": true, "errorMessage": "Enter an Untappd venue URL." },
            { "type": "Input.Text", "id": "name", "label": "Display name (optional)", "placeholder": "Defaults to URL slug" }
          ],
          "actions": [ { "type": "Action.Submit", "title": "Track venue" } ]
        }
        """;
    }

    public override CommandResult SubmitForm(string inputs)
    {
        var formInput = JsonNode.Parse(inputs)?.AsObject();
        if (formInput is null) return Toast("Invalid form input.", keepOpen: true);

        var result = _repository.AddTrackedVenue(formInput["url"]?.ToString() ?? string.Empty, formInput["name"]?.ToString());
        return result.Ok ? Toast(result.Message, keepOpen: false) : Toast(result.Message, keepOpen: true);
    }

    private static CommandResult Toast(string message, bool keepOpen) => CommandResult.ShowToast(new ToastArgs
    {
        Message = message,
        Result = keepOpen ? CommandResult.KeepOpen() : CommandResult.GoBack(),
    });
}
