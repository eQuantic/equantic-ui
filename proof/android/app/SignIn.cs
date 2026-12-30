using eQuantic.UI.Primitives;

namespace AutofillProbe;

/// <summary>A sign-in, with a field that asks for nothing and one that refuses, and what the app was handed written below.</summary>
public sealed class SignIn : StatefulComponent
{
    /// <summary>Read at run time, so the machine makes the whole number and not the compiler.</summary>
    public static float Widest = float.Parse("3.4028235E+38", System.Globalization.CultureInfo.InvariantCulture);

    private string _user = "";
    private string _password = "";
    private string _notes = "";
    private string _guest = "";
    private bool _sent;
    private int _userRuns;
    private int _passwordRuns;

    public override VisualNode Build(ComponentContext context)
    {
        Console.WriteLine(_sent ? $"PROBE sent {_user}/{_password}" : $"PROBE held {_user}/{_password} runs {_userRuns}/{_passwordRuns}");
        if (_sent) return new SafeArea(Column(gap: Space.S3, children: [Text("Welcome", TypeRole.Heading, context.Theme.TextPrimary)]));
        return new SafeArea(Column(gap: Space.S3, children:
        [
            TextInput(_user, v => SetState(() => { _user = v; _userRuns++; }), "User", autofill: Autofill.Username),
            // The vocabulary's own field, which says what its Enter does.
            Box(new BoxStyle { Width = SizeValue.Fill, Padding = EdgeInsets.All(12) },
                TextEntry(_password, v =>
                    {
                        // An app that is slow to answer one letter: what comes after it waits, and arrives in one go.
                        if (v.EndsWith('l') || v.EndsWith('S')) System.Threading.Thread.Sleep(4000);
                        SetState(() => { _password = v; _passwordRuns++; });
                    }, "Password", "Password", obscure: true,
                    onSubmit: () => SetState(() => _sent = true), autofill: Autofill.CurrentPassword)),
            TextInput(_notes, v => SetState(() => _notes = v), "Notes"),
            TextInput(_guest, v => SetState(() => _guest = v), "Guest", kind: TextEntryKind.Email, autofill: Autofill.None),
            Text($"held {_user}/{_password} runs {_userRuns}/{_passwordRuns}", TypeRole.BodyM, context.Theme.TextPrimary),
            Button("Enter", onPressed: () => SetState(() => _sent = true)),
        ]));
    }
}
