using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using NotesProbe;

public partial class Program
{
    public static PhotonApplication CreateApp(string[] args)
    {
        var builder = PhotonApplication.CreateBuilder(args);
        builder.UseTheme(PhotonTheme.Instance);
        builder.Configure(photon => { photon.Title = "Notes probe"; photon.Width = 640; photon.Height = 480; });
        return builder.Build().UseRoot<AppShell>();
    }
}
