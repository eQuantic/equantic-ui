using System.Globalization;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An upload's refusal says why in the page's language (#2026). A person on a European Portuguese back office
/// who picked iPhone ProRAW photographs read each row of the <c>FileUpload</c> say "Only .jpg, .jpeg, .png,
/// .webp files are accepted here.", beside the area's buttons and labels, which the SDK already gave in
/// Portuguese: the policy wrote both of its refusals as English sentences, and the size in bytes where the
/// area's hint said megabytes.
/// <para>
/// The area is drawn here as the server and Photon draw it, through the real <c>ResourceManager</c> under the
/// page's culture, over a target that refuses what the policy refuses before it sends, as every target does.
/// The browser's half, the same component transpiled over the culture's catalogue, is
/// <c>file-upload.spec.ts</c>; the server's answer to the same file is <c>UploadsTests</c>.
/// </para>
/// </summary>
public sealed class UploadRefusalCultureTests
{
    private static readonly UploadPolicy Photos = new("photos",
        [new FileFilter("Photographs", "jpg", "jpeg", "png", "webp")], 25 * 1024 * 1024);

    [Theory]
    [InlineData("pt-PT", "IMG_4972.dng", 4096, "Escolher ficheiros", "Aqui só se aceitam ficheiros JPG, JPEG, PNG, WEBP.")]
    [InlineData("pt-PT", "bolo.jpg", 26L * 1024 * 1024, "Escolher ficheiros", "O ficheiro tem mais de 25 MB, o máximo aceite aqui.")]
    [InlineData("pt-BR", "IMG_4972.dng", 4096, "Escolher arquivos", "Aqui só são aceitos arquivos JPG, JPEG, PNG, WEBP.")]
    [InlineData("es", "bolo.jpg", 26L * 1024 * 1024, "Elegir archivos", "El archivo supera los 25 MB que se aceptan aquí.")]
    [InlineData("en", "IMG_4972.dng", 4096, "Choose files", "Only JPG, JPEG, PNG, WEBP files are accepted here.")]
    [InlineData("en", "bolo.jpg", 26L * 1024 * 1024, "Choose files", "The file is larger than the 25 MB accepted here.")]
    public void ARefusedFilesRow_SaysWhyInThePagesCulture(string culture, string name, long size, string choose,
        string reason)
    {
        var uploads = new RefusingTarget();
        using var picker = CapabilityScope.With<IFilePicker>(new Picker(new Photograph(name, size)));
        using var target = CapabilityScope.With<IUploads>(uploads);
        using var tester = new ComponentTester(culture: CultureInfo.GetCultureInfo(culture));

        tester.Pump(new FileUpload(Photos, _ => { }));
        // The first frame is the server's, disabled; the area enables itself once it is mounted.
        tester.Pump();
        tester.Tap(choose);
        tester.Pump();

        uploads.Sent.Should().BeEmpty("a file the policy refuses is refused before a byte is sent");
        tester.Find(reason).Role.Should().Be(SemanticRole.StaticText);
        // The formats as the hint names them and the size in its unit, never the policy's own spelling in bytes.
        tester.Html.Should().NotContain(".jpg, .jpeg").And.NotContain("bytes");
    }

    /// <summary>
    /// The words the row says are the words the server answers with: both come from
    /// <see cref="SdkStrings.UploadRefused"/>, in every language the SDK keeps.
    /// </summary>
    [Theory]
    [InlineData("pt", "Aqui só se aceitam ficheiros JPG, JPEG, PNG, WEBP.", "O ficheiro tem mais de 25 MB, o máximo aceite aqui.")]
    [InlineData("pt-PT", "Aqui só se aceitam ficheiros JPG, JPEG, PNG, WEBP.", "O ficheiro tem mais de 25 MB, o máximo aceite aqui.")]
    [InlineData("pt-AO", "Aqui só se aceitam ficheiros JPG, JPEG, PNG, WEBP.", "O ficheiro tem mais de 25 MB, o máximo aceite aqui.")]
    [InlineData("pt-BR", "Aqui só são aceitos arquivos JPG, JPEG, PNG, WEBP.", "O arquivo tem mais de 25 MB, o máximo aceito aqui.")]
    [InlineData("es", "Aquí solo se aceptan archivos JPG, JPEG, PNG, WEBP.", "El archivo supera los 25 MB que se aceptan aquí.")]
    [InlineData("en", "Only JPG, JPEG, PNG, WEBP files are accepted here.", "The file is larger than the 25 MB accepted here.")]
    [InlineData("fr", "Only JPG, JPEG, PNG, WEBP files are accepted here.", "The file is larger than the 25 MB accepted here.")]
    public void BothRefusals_AreTheSdksWords_InEveryLanguageItKeeps(string culture, string format, string size)
    {
        InCulture(culture, () => SdkStrings.UploadRefused(Photos, UploadRefusal.Format)).Should().Be(format);
        InCulture(culture, () => SdkStrings.UploadRefused(Photos, UploadRefusal.Size)).Should().Be(size);
    }

    /// <summary>The formats are named as the hint names them, each once, whatever case or dot a filter
    /// wrote, and the size in the hint's unit, written in the page's culture.</summary>
    [Fact]
    public void TheRefusal_NamesTheFormatsAndTheSizeAsTheHintDoes()
    {
        var models = new UploadPolicy("models",
            [new FileFilter("3D models", "stl", ".OBJ"), new FileFilter("Again", "STL", "")], 3_355_443);

        InCulture("en", () => SdkStrings.UploadRefused(models, UploadRefusal.Format))
            .Should().Be("Only STL, OBJ files are accepted here.");
        InCulture("pt-PT", () => SdkStrings.UploadRefused(models, UploadRefusal.Size))
            .Should().Be("O ficheiro tem mais de 3,2 MB, o máximo aceite aqui.");
    }

    /// <summary>A target that gives a reason of its own failed for that reason: server rendering, with nothing to
    /// send through, says so whatever the policy answers, and the area shows that, not a refusal (#2026).</summary>
    [Fact]
    public void AnUploadThatFailedWithAReason_NamesNoRefusal()
    {
        var photograph = new Photograph("IMG_4972.dng", 4096);

        new HeldUpload(photograph, Photos, UploadState.Failed, "This page cannot upload a file until it runs in the browser.")
            .Refusal.Should().BeNull();
        new HeldUpload(photograph, Photos, UploadState.Failed).Refusal.Should().Be(UploadRefusal.Format);
        new HeldUpload(photograph, Photos, UploadState.Waiting).Refusal.Should().BeNull();
    }

    private static T InCulture<T>(string culture, Func<T> read)
    {
        var (ui, format) = (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return read();
        }
        finally
        {
            (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture) = (ui, format);
        }
    }

    /// <summary>A photograph the person chose, whose bytes no test reads.</summary>
    private sealed class Photograph(string name, long size) : PickedFile(name, "image/jpeg", size)
    {
        public override ValueTask<byte[]> ReadAllBytesAsync(CancellationToken cancellationToken = default) => new([]);

        public override ValueTask<string> ReadAllTextAsync(CancellationToken cancellationToken = default) => new("");
    }

    /// <summary>A picker that answers at once with the file the person chose.</summary>
    private sealed class Picker(PickedFile chosen) : IFilePicker
    {
        public bool IsAvailable => true;

        public ValueTask<PickedFile?> PickFileAsync(IReadOnlyList<FileFilter>? filters = null,
            CancellationToken cancellationToken = default) => new(chosen);

        public ValueTask<IReadOnlyList<PickedFile>> PickFilesAsync(IReadOnlyList<FileFilter>? filters = null,
            CancellationToken cancellationToken = default) => new([chosen]);
    }

    /// <summary>A target as every target is: it asks the policy first, and fails what it refuses before it
    /// sends a byte, with no words of its own. What it accepts it keeps waiting, and records.</summary>
    private sealed class RefusingTarget : IUploads
    {
        public List<PickedFile> Sent { get; } = [];

        public bool IsAvailable => true;

        public Upload Start(PickedFile file, UploadPolicy policy)
        {
            var refused = policy.RefusalOf(file.Name, file.Size) is not null;
            if (!refused) Sent.Add(file);
            return new HeldUpload(file, policy, refused ? UploadState.Failed : UploadState.Waiting);
        }
    }

    private sealed class HeldUpload(PickedFile file, UploadPolicy policy, UploadState state, string? error = null)
        : Upload(file, policy)
    {
        public override UploadState State => state;

        public override long Sent => 0;

        public override string? Error => error;

        public override UploadedFile? Result => null;

        public override void Pause()
        {
        }

        public override void Resume()
        {
        }

        public override void Cancel()
        {
        }

        public override IDisposable Subscribe(Action<Upload> onChanged) => new Nothing();
    }

    private sealed class Nothing : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
