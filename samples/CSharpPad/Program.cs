using eQuantic.CSharpPad;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;

/// <summary>
/// C# PAD: two files of one project, side by side, each in a code editor that completes from both.
/// </summary>
public partial class Program
{
    public static PhotonApplication CreateApp(string[] args)
    {
        var builder = PhotonApplication.CreateBuilder(args);
        builder.UseTheme(PhotonTheme.Instance);
        builder.Configure(photon =>
        {
            photon.Title = "C# Pad";
            photon.Width = 1100;
            photon.Height = 640;
        });
        return builder.Build().UseRoot<Pad>();
    }
}
