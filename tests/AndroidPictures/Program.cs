using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests.AndroidPictures;

public partial class Program
{
    public static PhotonApplication CreateApp(string[] args)
    {
        LoaderCheck.Run();
        var builder = PhotonApplication.CreateBuilder(args);
        builder.UseTheme(PhotonTheme.Instance);
        return builder.Build().UseRoot<PicturesPage>();
    }
}
