using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using AutofillProbe;

public partial class Program
{
    public static PhotonApplication CreateApp(string[] args)
    {
        var builder = PhotonApplication.CreateBuilder(args);
        builder.UseTheme(PhotonTheme.Instance);
        builder.Configure(photon => { photon.Title = "Probe"; photon.Width = 390; photon.Height = 844; });
        return builder.Build().UseRoot<SignIn>();
    }
}
