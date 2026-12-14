using BenchBoard.Components;
using BenchBoard.Data;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace BenchBoard.Pages;

/// <summary>
/// The form: eight validated fields, a submit that the server answers with a reference, and the
/// confirmation that shows it. The same rules run in the browser before anything is sent.
/// </summary>
[Page("/form", Title = "BenchBoard form")]
public sealed class FormPage : StatefulComponent
{
    private string _name = "";
    private string _email = "";
    private string _age = "";
    private string _city = "";
    private string _country = "";
    private string _company = "";
    private string _message = "";
    private bool _terms;
    private FormErrors? _errors;
    private string _confirmation = "";

    /// <summary>Runs on the server: the reference the confirmation shows.</summary>
    [ServerAction]
    public Task<Receipt> Submit(FormEntry entry) => Task.FromResult(Receipt.Of(entry));

    private async Task Send()
    {
        var entry = new FormEntry(_name, _email, _age, _city, _country, _company, _message, _terms);
        var errors = FormErrors.Of(entry);
        if (errors.Count > 0)
        {
            SetState(() =>
            {
                _errors = errors;
                _confirmation = "";
            });
            return;
        }

        var receipt = await Submit(entry);
        SetState(() =>
        {
            _errors = errors;
            _confirmation = $"Thanks {_name}, your reference is {receipt.Reference}";
        });
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        VisualNode Problem(string id, string message) =>
            message.Length == 0
                ? Box()
                : new Text(message, TypeRole.Caption, theme.Colors(Variant.Destructive).Base) { Bookmark = id };

        VisualNode Field(string id, string label, string value, Action<string> change, string error) =>
            new TextInput(value, change, title: label, error: error.Length == 0 ? null : Problem($"{id}-error", error))
                { Bookmark = id };

        var errors = _errors;
        return new AppFrame("/form", Column(gap: Space.S3, children: [
            Field("f-name", "Name", _name, value => SetState(() => _name = value), errors?.Name ?? ""),
            Field("f-email", "Email", _email, value => SetState(() => _email = value), errors?.Email ?? ""),
            Field("f-age", "Age", _age, value => SetState(() => _age = value), errors?.Age ?? ""),
            Field("f-city", "City", _city, value => SetState(() => _city = value), errors?.City ?? ""),
            Field("f-country", "Country", _country, value => SetState(() => _country = value), errors?.Country ?? ""),
            Field("f-company", "Company", _company, value => SetState(() => _company = value), errors?.Company ?? ""),
            Field("f-message", "Message", _message, value => SetState(() => _message = value), errors?.Message ?? ""),
            Column(gap: Space.S1, children: [
                new Checkbox(_terms, () => SetState(() => _terms = !_terms), title: "I accept the terms") { Bookmark = "f-terms" },
                Problem("f-terms-error", errors?.Terms ?? ""),
            ]),
            new Button("Submit", onPressed: () => _ = Send()) { Bookmark = "submit" },
            errors is { Count: > 0 }
                ? new Text($"{errors.Count} fields need attention", TypeRole.BodyM, theme.TextSecondary) { Bookmark = "error-summary" }
                : Box(),
            _confirmation.Length > 0
                ? new Text(_confirmation, TypeRole.BodyL, theme.TextPrimary) { Bookmark = "confirmation" }
                : Box(),
        ]));
    }
}
