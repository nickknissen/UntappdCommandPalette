using System.Text.Json.Nodes;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using UntappdCommandPalette.Data;

namespace UntappdCommandPalette.Pages;

internal sealed partial class ResetCollectionFormContent : FormContent
{
    private readonly UntappdRepository _repository;

    public ResetCollectionFormContent(UntappdRepository repository)
    {
        _repository = repository;
        DataJson = "{}";
        TemplateJson = """
        {
          "type": "AdaptiveCard",
          "$schema": "http://adaptivecards.io/schemas/adaptive-card.json",
          "version": "1.5",
          "body": [
            { "type": "TextBlock", "text": "Reset Local Collection", "weight": "Bolder", "wrap": true },
            { "type": "TextBlock", "text": "This removes tracked venues, tracked users, feeds, activity, known breweries, known beers, aliases, and availability. This cannot be undone.", "wrap": true },
            { "type": "Input.Text", "id": "confirmation", "label": "Type RESET to confirm", "isRequired": true, "errorMessage": "Type RESET to confirm." }
          ],
          "actions": [ { "type": "Action.Submit", "title": "Reset Local Collection" } ]
        }
        """;
    }

    public override CommandResult SubmitForm(string inputs)
    {
        var formInput = JsonNode.Parse(inputs)?.AsObject();
        if (formInput is null) return Toast("Invalid form input.", keepOpen: true);

        var confirmation = formInput["confirmation"]?.ToString() ?? string.Empty;
        if (!string.Equals(confirmation.Trim(), "RESET", System.StringComparison.Ordinal))
        {
            return Toast("Type RESET to confirm.", keepOpen: true);
        }

        _repository.ResetLocalCollection();
        return Toast("Local Collection reset.", keepOpen: false);
    }

    private static CommandResult Toast(string message, bool keepOpen) => CommandResult.ShowToast(new ToastArgs
    {
        Message = message,
        Result = keepOpen ? CommandResult.KeepOpen() : CommandResult.GoBack(),
    });
}
