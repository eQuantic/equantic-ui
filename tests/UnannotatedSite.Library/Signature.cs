namespace UnannotatedSite.Library;

/// <summary>Who signed a note: a text, or a null one where nobody did, which this project's C# says nothing of.</summary>
public static class Signature
{
    public static string Of(string note) => note == "tea" ? "Ana" : null;

    /// <summary>The line under a note, written here, where annotations are off.</summary>
    public static string Line(string note)
    {
        var line = "by " + Of(note) + $", for {Of(note)}";
        line += Of(note);
        return line + ".";
    }
}
