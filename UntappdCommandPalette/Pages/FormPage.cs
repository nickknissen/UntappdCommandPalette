using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace UntappdCommandPalette.Pages;

internal sealed partial class FormPage : ContentPage
{
    private readonly FormContent _form;

    public FormPage(FormContent form, string title, string id)
    {
        _form = form;
        Title = title;
        Name = title;
        Id = id;
        Icon = Icons.App;
    }

    public override IContent[] GetContent() => [_form];
}
