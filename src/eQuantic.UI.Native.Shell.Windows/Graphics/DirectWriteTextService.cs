using System.Globalization;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows.Graphics;

/// <summary>
/// The W4 text service on Windows — DirectWrite for layout and Direct2D for the raster, SYSTEM
/// components only (the zero third-party rule, as CoreText is on the Mac): ONE engine serves both
/// <see cref="ITextMeasurer"/> (layout line breaks) and <see cref="ITextRasterizer"/> (A8 coverage
/// rasters), so breaks agree by construction. Lines sit on the STYLE's line-height grid — uniform
/// line spacing with the font's ascent+descent centred in it, the same arithmetic the Mac does by
/// hand — and the raster draws through a scaled transform, so wrapping happens in dp while pixels
/// come out at device scale.
/// <para>
/// The face is the system's: <c>Segoe UI</c> for text, <c>Cascadia Mono</c> — Windows 11's own
/// monospaced face — for code, falling back to <c>Consolas</c> where Cascadia is not installed. A
/// weight is asked for as the number it is (400, 600, 700): DirectWrite picks the nearest face the
/// family has, which for Segoe UI is a real cut at every one of them.
/// </para>
/// <para>
/// Coverage is LINEAR — custom rendering params with gamma 1.0 and no contrast enhancement — because
/// the engine tints and blends it in linear light itself, and CoreText's alpha-only contexts hand
/// over the same thing. The default parameters would bake a display gamma into the coverage and
/// every glyph would come out heavier on Windows than on the Mac for no reason anyone chose.
/// </para>
/// <para>
/// A cut block ends in a trailing ellipsis INSIDE the measurement, as <see cref="ITextMeasurer"/>
/// promises (#170): the last line it shows is laid out again from where it starts to the end of its
/// paragraph, on one line, and DirectWrite's own trimming cuts it to the box at a character and puts
/// its ellipsis sign, set in the line's face, inside the width (<see cref="CutLine"/>).
/// </para>
/// v1 fence: a per-process format cache.
/// </summary>
public sealed unsafe class DirectWriteTextService : ITextMeasurer, ITextRasterizer, IDisposable
{
    private readonly void* _factory;          // IDWriteFactory
    private readonly void* _d2d;              // ID2D1Factory
    private readonly void* _wic;              // IWICImagingFactory
    private readonly void* _collection;       // IDWriteFontCollection (system)
    private readonly void* _renderingParams;  // IDWriteRenderingParams (linear coverage)
    private void* _unjoined;                   // IDWriteTypography: a tracked run's features
    private readonly string _textFamily;
    private readonly string _monoFamily;
    private readonly string _locale;
    private readonly Dictionary<FormatKey, Format> _formats = new();
    private bool _disposed;

    // The faces the app SHIPS (#1055): each file handed to DirectWrite from memory and made into a
    // collection of its own, and text in a family that ships files set from the collection of the ONE
    // file ShippedFaces.FileFor chooses for its weight and slant, as on every other target (#1099). A
    // collection of the whole family left that choice to DirectWrite, by the names and the weights it
    // reads in the files, where the family's catalog is what decides on every other target: a family
    // the theme named otherwise than its file fell back, and a file the catalog weighs bold but that
    // declares 400 drew with a bold DirectWrite simulates. The system's collection keeps every other
    // family. Built when the first such family is asked for; where the system predates in-memory font
    // files (Windows 10 before 1703), a shipped family is left to fall back and is reported, as any
    // family the machine does not have is.
    private readonly ShippedFaces _shipped;
    private void* _factory5;              // IDWriteFactory5
    private void* _memoryLoader;          // IDWriteInMemoryFontFileLoader, registered with the factory
    private readonly Dictionary<FontFile, ShippedFace> _shippedFaces = new();

    private readonly record struct FormatKey(float Size, float LineHeight, FontWeight Weight, bool Mono, bool Italic, FontFamily? Family,
        float Tracking);

    /// <summary>One shipped file as DirectWrite holds it: a collection of that file alone (an
    /// IDWriteFontCollection1), and the family and the weight DirectWrite reads in it.</summary>
    private readonly record struct ShippedFace(nint Collection, string Family, int Weight);

    /// <summary>A text format and the metrics of the face it resolved to, in dp at its size.</summary>
    private sealed unsafe class Format
    {
        public void* Handle;
        public float Ascent;
        public float Descent;
        /// <summary>The height of one line on the style's grid, in dp.</summary>
        public float LineHeight;
        /// <summary>The space after every character, in dp: the style's tracking (#2584), which DirectWrite takes on
        /// a layout rather than on a format, so <see cref="Layout"/> sets it on each one made from this.</summary>
        public float Tracking;
        /// <summary>The ellipsis a cut line in this format ends with (an IDWriteInlineObject), made the
        /// first time a line in it is cut.</summary>
        public void* Sign;
    }

    public DirectWriteTextService()
    {
        Com.EnsureInitialized();
        _factory = DWrite.CreateFactory();
        _d2d = D2D.CreateFactory();
        _wic = Wic.CreateFactory();

        void* collection;
        Com.Check(DWrite.GetSystemFontCollection(_factory, &collection), "system font collection");
        _collection = collection;

        _shipped = new ShippedFaces(RegisterShipped);
        _textFamily = FirstInstalled("Segoe UI") ?? FirstInstalled("Arial") ?? "Segoe UI";
        _monoFamily = FirstInstalled("Cascadia Mono") ?? FirstInstalled("Consolas") ?? _textFamily;
        _locale = CultureInfo.CurrentUICulture.Name is { Length: > 0 } name ? name : "en-us";

        void* renderingParams;
        Com.Check(DWrite.CreateCustomRenderingParams(_factory, 1.0f, 0f, 0f, DWrite.PixelGeometryFlat,
            DWrite.RenderingModeNaturalSymmetric, &renderingParams), "rendering params");
        _renderingParams = renderingParams;
    }

    /// <summary>The family the system's own UI is set in, and the monospaced one beside it.</summary>
    public string TextFamily => _textFamily;

    public string MonoFamily => _monoFamily;

    private string? FirstInstalled(string family)
    {
        uint index;
        int exists;
        fixed (char* name = family)
        {
            if (DWrite.FindFamilyName(_collection, name, &index, &exists) < 0) return null;
        }
        return exists != 0 ? family : null;
    }

    /// <summary>Whether <paramref name="collection"/> has this family — the question DirectWrite
    /// answers directly, so nothing has to compare a name it got back against the one it asked for.</summary>
    private static bool HasFamily(void* collection, string family)
    {
        uint index;
        int exists;
        fixed (char* name = family)
        {
            if (DWrite.FindFamilyName(collection, name, &index, &exists) < 0) return false;
        }
        return exists != 0;
    }

    /// <summary>One shipped file, handed to DirectWrite from memory and made into a collection of its own.</summary>
    private bool RegisterShipped(FontFile file, byte[] bytes)
    {
        if (_memoryLoader is null)
        {
            _factory5 = DWrite.QueryFactory5(_factory);
            if (_factory5 is null) return false;
            void* loader;
            if (DWrite.CreateInMemoryFontFileLoader(_factory5, &loader) < 0) return false;
            if (DWrite.RegisterFontFileLoader(_factory, loader) < 0)
            {
                Com.Release(loader);
                return false;
            }
            _memoryLoader = loader;
        }

        void* fontFile = null;
        void* builder = null;
        void* fontSet = null;
        void* collection = null;
        try
        {
            fixed (byte* data = bytes)
            {
                if (DWrite.CreateInMemoryFontFileReference(_memoryLoader, _factory, data, (uint)bytes.Length, null, &fontFile) < 0)
                    return false;
            }
            if (DWrite.CreateFontSetBuilder1(_factory5, &builder) < 0) return false;
            if (DWrite.AddFontFile(builder, fontFile) < 0) return false;
            if (DWrite.CreateFontSet(builder, &fontSet) < 0) return false;
            if (DWrite.CreateFontCollectionFromFontSet(_factory5, fontSet, &collection) < 0) return false;
            if (FaceIn(collection) is not { } face) return false;
            // The collection holds the set, and the set the file, so neither is kept apart from it.
            _shippedFaces[file] = new ShippedFace((nint)collection, face.Family, face.Weight);
            collection = null;
            return true;
        }
        finally
        {
            Com.Release(ref collection);
            Com.Release(ref fontSet);
            Com.Release(ref builder);
            Com.Release(ref fontFile);
        }
    }

    /// <summary>
    /// The face a collection of one file holds: the name DirectWrite reads in the file for its family,
    /// the one text is set in from that collection whatever the theme calls the family, and the weight
    /// it reads there. The face is the file's own, not one of the bold or oblique faces DirectWrite may
    /// lay over it in the family's list. Null when the file holds no face DirectWrite can name.
    /// </summary>
    private static (string Family, int Weight)? FaceIn(void* collection)
    {
        void* family = null;
        void* names = null;
        try
        {
            if (DWrite.GetFontFamily(collection, 0, &family) < 0) return null;
            if (DWrite.GetFamilyNames(family, &names) < 0) return null;
            uint length;
            if (DWrite.GetStringLength(names, 0, &length) < 0 || length == 0) return null;
            var name = new char[length + 1];
            fixed (char* buffer = name)
            {
                if (DWrite.GetString(names, 0, buffer, length + 1) < 0) return null;
            }

            var count = DWrite.GetFontCount(family);
            for (uint index = 0; index < count; index++)
            {
                void* font = null;
                try
                {
                    if (DWrite.GetFont(family, index, &font) < 0) return null;
                    if (DWrite.GetSimulations(font) == DWrite.SimulationsNone)
                        return (new string(name, 0, (int)length), DWrite.GetWeight(font));
                }
                finally
                {
                    Com.Release(ref font);
                }
            }
            return null;
        }
        finally
        {
            Com.Release(ref names);
            Com.Release(ref family);
        }
    }

    private Format FormatFor(float size, float lineHeight, FontWeight weight, bool mono, bool italic,
        FontFamily? named, float tracking)
    {
        var key = new FormatKey(size, lineHeight, weight, mono, italic, named, tracking);
        if (_formats.TryGetValue(key, out var cached)) return cached;

        // The app's face when it named one, the system's otherwise. DirectWrite substitutes for an
        // unknown family exactly as CoreText does, and the collection is already open here — so the
        // family is checked BEFORE it is asked for, and an absent one falls back to the system face
        // rather than to whatever DirectWrite chooses.
        var family = mono ? _monoFamily : _textFamily;
        var collection = _collection;
        var asked = (int)weight;
        FontFile? variable = null;
        if (named is { Name.Length: > 0 })
        {
            // A family that ships files is set from the collection of the ONE file ShippedFaces.FileFor
            // chooses, under the name DirectWrite reads in that file, and WHOLE or not at all: one whose
            // files did not all register is reported and falls back, never to an installed family of
            // the same name, which would hide the packaging error here alone.
            if (named.Files.Count > 0)
            {
                if (_shipped.Register(named) && ShippedFaces.FileFor(named, weight, italic) is { } file
                    && _shippedFaces.TryGetValue(file, out var face))
                {
                    collection = (void*)face.Collection;
                    // The theme's name when the file carries it, so a variable file whose instances
                    // DirectWrite groups into several families is set in the one the theme named; the
                    // name DirectWrite reads in the file otherwise.
                    family = HasFamily(collection, named.Name) ? named.Name : face.Family;
                    // The file's weight is the one the catalog gives it: a file drawn as it is is asked
                    // for at the weight DirectWrite reads in it, so no bold is laid over one the catalog
                    // weighs heavier than the file says. A heavier weight than a lighter file sets is
                    // asked for as it is, and DirectWrite emboldens what the family lacks.
                    if (ShippedFaces.IsDrawnAsItIs(file, weight)) asked = face.Weight;
                    // A variable file is set on its weight axis below. Measured on Windows 11: asked at
                    // the weight or at the file's own instance, its widths and its coverage are the same
                    // once the axis is set, so no bold is laid over it.
                    if (file.MinWeight < file.MaxWeight) variable = file;
                }
                else Primitives.FaceResolution.Missing(named.Name);
            }
            else if (HasFamily(_collection, named.Name)) family = named.Name;
            else Primitives.FaceResolution.Missing(named.Name);
        }
        var style = italic ? DWrite.StyleItalic : DWrite.StyleNormal;
        void* format;
        fixed (char* familyName = family)
        fixed (char* locale = _locale)
        {
            Com.Check(DWrite.CreateTextFormat(_factory, familyName, collection == _collection ? null : collection, asked, style,
                DWrite.StretchNormal, size, locale, &format), "text format creation");
        }
        Com.Check(DWrite.SetWordWrapping(format, DWrite.WordWrappingWrap), "word wrapping");
        if (variable is not null) SetWeightAxis(format, variable, weight);

        // The face's ascent and descent at this size, so the line box centres the glyph run on
        // OUR grid exactly as the Mac does — layout and raster agree on where a baseline is.
        var (ascent, descent) = FaceMetrics(collection, family, asked, style, size);
        var baseline = (lineHeight - (ascent + descent)) / 2 + ascent;
        Com.Check(DWrite.SetLineSpacing(format, DWrite.LineSpacingUniform, lineHeight, baseline), "line spacing");

        var created = new Format { Handle = format, Ascent = ascent, Descent = descent, LineHeight = lineHeight, Tracking = tracking };
        _formats[key] = created;   // per-process cache (the documented lifetime fence)
        return created;
    }

    /// <summary>
    /// Sets a variable file's <c>wght</c> axis at <paramref name="weight"/>, clamped to the range the family's
    /// catalog gives the file, as CoreText's variation attribute does on the Mac and as a browser does from
    /// an <c>@font-face</c> range (#1061). The axis is the format's (<c>IDWriteTextFormat3</c>, Windows 10
    /// 1809 on), so every layout made from it is set there. Where the system predates it, the file's own
    /// instance is drawn, as before.
    /// </summary>
    private static void SetWeightAxis(void* format, FontFile file, FontWeight weight)
    {
        var format3 = DWrite.QueryTextFormat3(format);
        if (format3 is null) return;
        try
        {
            var value = new DWrite.FontAxisValue
            {
                AxisTag = DWrite.AxisTagWeight,
                Value = Math.Clamp((int)weight, file.MinWeight, file.MaxWeight),
            };
            Com.Check(DWrite.SetFontAxisValues(format3, &value, 1), "weight axis");
        }
        finally
        {
            Com.Release(format3);
        }
    }

    private static (float Ascent, float Descent) FaceMetrics(void* collection, string family, int weight, uint style, float size)
    {
        void* fontFamily = null;
        void* font = null;
        try
        {
            uint index;
            int exists;
            fixed (char* name = family)
            {
                if (DWrite.FindFamilyName(collection, name, &index, &exists) < 0 || exists == 0)
                    return (size * 0.8f, size * 0.2f);
            }
            if (DWrite.GetFontFamily(collection, index, &fontFamily) < 0) return (size * 0.8f, size * 0.2f);
            if (DWrite.GetFirstMatchingFont(fontFamily, weight, DWrite.StretchNormal, style, &font) < 0)
                return (size * 0.8f, size * 0.2f);

            DWrite.FontMetrics metrics;
            DWrite.GetMetrics(font, &metrics);
            if (metrics.DesignUnitsPerEm == 0) return (size * 0.8f, size * 0.2f);
            var unit = size / metrics.DesignUnitsPerEm;
            return (metrics.Ascent * unit, metrics.Descent * unit);
        }
        finally
        {
            Com.Release(ref font);
            Com.Release(ref fontFamily);
        }
    }

    /// <summary>A laid-out block (caller releases). Unconstrained width is a very wide box: the
    /// wrap mode needs a number, and DirectWrite refuses infinity. A field being edited asks for the
    /// widest float instead, and gets the same box: the ink past the text is read from the box's right
    /// edge, and one that far away rounds the text's own width to nothing.</summary>
    private void* Layout(string content, Format format, float maxWidth, float maxHeight)
    {
        const float Unbounded = 100_000f;
        var width = float.IsFinite(maxWidth) && maxWidth > 0 ? MathF.Min(maxWidth, Unbounded) : Unbounded;
        void* layout;
        fixed (char* text = content)
        {
            Com.Check(DWrite.CreateTextLayout(_factory, text, (uint)content.Length, format.Handle,
                width, maxHeight, &layout), "text layout creation");
        }
        if (format.Tracking == 0) return layout;
        try
        {
            Track(layout, format.Tracking, new DWrite.TextRange(0, (uint)content.Length));
        }
        catch
        {
            Com.Release(layout);
            throw;
        }
        return layout;
    }

    /// <summary>Puts <paramref name="tracking"/> dp after every character of <paramref name="layout"/>, as the web's
    /// letter-spacing does, with no optional ligature left joined (#2584).</summary>
    private void Track(void* layout, float tracking, DWrite.TextRange whole)
    {
        var layout1 = DWrite.QueryTextLayout1(layout);
        if (layout1 is null)
            throw new PlatformNotSupportedException("DirectWrite has no IDWriteTextLayout1 here, which letter spacing needs");
        var answered = DWrite.SetCharacterSpacing(layout1, 0, tracking, 0, whole);
        Com.Release(layout1);
        Com.Check(answered, "character spacing");
        Com.Check(DWrite.SetTypography(layout, Unjoined(), whole), "a tracked run's font features");
    }

    /// <summary>The features a tracked run is shaped with: the ones DirectWrite shapes a run with by itself, less the
    /// optional ligatures. A list replaces that set, so the kerning and the contextual alternates are named too: with
    /// the ligatures alone, "AVAVAV" in Arial lost its kerning. Measured with these four, a run with no optional
    /// ligature is drawn byte for byte as one shaped with no list, in Latin, Arabic, Devanagari and Thai, and with
    /// combining marks. Made the first time a run is tracked.</summary>
    private void* Unjoined()
    {
        if (_unjoined is not null) return _unjoined;
        void* typography;
        Com.Check(DWrite.CreateTypography(_factory, &typography), "typography creation");
        try
        {
            Com.Check(DWrite.AddFontFeature(typography, new(DWrite.StandardLigatures, 0)), "standard ligatures off");
            Com.Check(DWrite.AddFontFeature(typography, new(DWrite.ContextualLigatures, 0)), "contextual ligatures off");
            Com.Check(DWrite.AddFontFeature(typography, new(DWrite.Kerning, 1)), "kerning on");
            Com.Check(DWrite.AddFontFeature(typography, new(DWrite.ContextualAlternates, 1)), "contextual alternates on");
        }
        catch
        {
            Com.Release(typography);
            throw;
        }
        return _unjoined = typography;
    }

    /// <summary>
    /// Every line's width, and its length in code units. DirectWrite gives the layout's ink width as one number and each
    /// line's length but not its width, so the widths are summed from the cluster metrics line by line — the same clusters
    /// it broke on.
    /// <para>
    /// The spaces a wrap falls on take no room, and those a paragraph ends with take their advance, up to the room there is:
    /// a rich text asks for the gap between two of its words as a lone space, and a field's caret stands after a text that
    /// may end in one. They took none, so a rich text drew its words one against the other (#@@SPACE@@).
    /// </para>
    /// </summary>
    private static (float Width, int Length)[] Lines(void* layout)
    {
        uint lineCount = 0;
        DWrite.GetLineMetrics(layout, null, 0, &lineCount);
        if (lineCount == 0) return [];
        var lines = new DWrite.LineMetrics[lineCount];
        fixed (DWrite.LineMetrics* linePtr = lines)
            Com.Check(DWrite.GetLineMetrics(layout, linePtr, lineCount, &lineCount), "line metrics");

        uint clusterCount = 0;
        DWrite.GetClusterMetrics(layout, null, 0, &clusterCount);
        var clusters = new DWrite.ClusterMetrics[Math.Max(1, clusterCount)];
        if (clusterCount > 0)
        {
            fixed (DWrite.ClusterMetrics* clusterPtr = clusters)
                Com.Check(DWrite.GetClusterMetrics(layout, clusterPtr, clusterCount, &clusterCount), "cluster metrics");
        }

        var room = DWrite.GetMaxWidth(layout);
        var result = new (float Width, int Length)[lineCount];
        var cluster = 0;
        for (var line = 0; line < lineCount; line++)
        {
            var remaining = (int)lines[line].Length;
            var advance = 0f;
            var ink = 0f;
            while (remaining > 0 && cluster < clusterCount)
            {
                var c = clusters[cluster++];
                remaining -= c.Length;
                if (c.IsNewline) continue;
                advance += c.Width;
                if (!c.IsWhitespace) ink = advance;
            }
            var wrapped = line + 1 < lineCount && lines[line].NewlineLength == 0;
            result[line] = (wrapped ? ink : WithItsLastSpaces(ink, advance, room), (int)lines[line].Length);
        }
        return result;
    }

    /// <summary>The width of a line that ends its paragraph: the spaces it ends with take what the room leaves them.</summary>
    private static float WithItsLastSpaces(float ink, float advance, float room) => MathF.Min(advance, MathF.Max(ink, room));

    /// <summary>Where line <paramref name="index"/> starts in the content, in code units.</summary>
    private static int StartOf((float Width, int Length)[] lines, int index)
    {
        var start = 0;
        for (var i = 0; i < index; i++) start += lines[i].Length;
        return start;
    }

    /// <summary>
    /// The last line a cut block shows, as both <see cref="Measure"/> and <see cref="Rasterize"/> take
    /// it, so the width measured and the glyphs drawn are one line (#170). The caller releases
    /// <c>Layout</c>.
    /// <para>
    /// The line the wrap gave already fits, so trimming IT would only put the mark after the last word
    /// that fit, short of where a truncation runs to: measured, a 160 box held the wrapped
    /// paragraph's last line and its ellipsis at 133.09 with the block trimmed by height, and at 148.24
    /// with the line rebuilt. So the line is laid out again from where it starts to the end of its
    /// paragraph, without wrapping, and DirectWrite's trimming cuts THAT at a character and puts its
    /// ellipsis sign inside the box, as CoreText's truncation does on the Mac.
    /// </para>
    /// <para>
    /// A line that ends its paragraph is not cut: the rest of the paragraph fits, nothing is trimmed,
    /// and no mark is drawn, as the stand-in measurer stops at a hard break without one. The line is
    /// laid out up to its break, so the paragraphs after it are not drawn. <c>Trimmed</c> is what
    /// DirectWrite did, not what was asked for, so the flag and the glyphs never disagree.
    /// </para>
    /// </summary>
    private (nint Layout, float Width, bool Trimmed) CutLine(string content, int start, Format format, float maxWidth)
    {
        var rest = content[Math.Min(start, content.Length)..];
        var layout = TrimmedLine(rest, format, maxWidth);
        var first = FirstLine(layout);
        if (first.NewlineLength > 0 || first.Length < rest.Length)
        {
            // The rest held a hard break, and DirectWrite broke there even without wrapping: the line
            // is laid out again from the text before the break alone.
            Com.Release(layout);
            layout = TrimmedLine(rest[..(int)(first.Length - first.NewlineLength)], format, maxWidth);
            first = FirstLine(layout);
        }
        DWrite.TextMetrics metrics;
        var answered = DWrite.GetMetrics(layout, &metrics);
        if (answered < 0) Com.Release(layout);
        Com.Check(answered, "trimmed line metrics");
        return first.IsTrimmed != 0
            ? ((nint)layout, metrics.Width, true)
            : ((nint)layout, WithItsLastSpaces(metrics.Width, metrics.WidthIncludingTrailingWhitespace, maxWidth), false);
    }

    /// <summary>One line of <paramref name="text"/>, unwrapped and trimmed at a character to
    /// <paramref name="maxWidth"/> with the format's ellipsis. The caller releases it. Its box is one
    /// line tall from the start, the height <see cref="Rasterize"/> reads its overhang at, so the line
    /// measured and the line drawn are trimmed in the same box.</summary>
    private void* TrimmedLine(string text, Format format, float maxWidth)
    {
        var layout = Layout(text, format, maxWidth, format.LineHeight);
        try
        {
            Com.Check(DWrite.SetWordWrapping(layout, DWrite.WordWrappingNoWrap), "no wrapping");
            if (format.Sign is null)
            {
                void* sign;
                Com.Check(DWrite.CreateEllipsisTrimmingSign(_factory, format.Handle, &sign), "ellipsis trimming sign");
                format.Sign = sign;
            }
            var trimming = new DWrite.Trimming { Granularity = DWrite.TrimmingGranularityCharacter };
            Com.Check(DWrite.SetTrimming(layout, &trimming, format.Sign), "trimming");
            return layout;
        }
        catch
        {
            Com.Release(layout);
            throw;
        }
    }

    private static DWrite.LineMetrics FirstLine(void* layout)
    {
        uint count = 0;
        DWrite.GetLineMetrics(layout, null, 0, &count);
        if (count == 0) return default;
        var lines = new DWrite.LineMetrics[count];
        fixed (DWrite.LineMetrics* pointer = lines)
            Com.Check(DWrite.GetLineMetrics(layout, pointer, count, &count), "line metrics");
        return lines[0];
    }

    public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
    {
        var size = style.ScaledSize(typeScale);
        var lineHeight = style.ScaledLineHeight(typeScale);
        if (content.Length == 0)
            return new TextMeasurement(0, lineHeight, lineHeight, [new MeasuredLine(0, false, 0, 0)]);

        var format = FormatFor(size, lineHeight, style.Weight, style.Mono, style.Italic, style.Family,
            style.ScaledTracking(typeScale));
        var layout = Layout(content, format, maxWidth, 1_000_000f);
        try
        {
            var lines = Lines(layout);
            var shown = maxLines > 0 ? Math.Min(lines.Length, maxLines) : lines.Length;
            var measured = new List<MeasuredLine>(Math.Max(1, shown));
            var maxLineWidth = 0f;
            var start = 0;
            for (var i = 0; i < shown; start += lines[i++].Length)
            {
                var (width, ellipsized) = (lines[i].Width, false);
                if (i == shown - 1 && shown < lines.Length)
                {
                    var cut = CutLine(content, start, format, maxWidth);
                    Com.Release((void*)cut.Layout);
                    (width, ellipsized) = (cut.Width, cut.Trimmed);
                }
                measured.Add(new MeasuredLine(width, ellipsized, start,
                    ellipsized ? HardBreak.Next(content, start) : HardBreak.Before(content, start, start + lines[i].Length)));
                maxLineWidth = MathF.Max(maxLineWidth, width);
            }
            if (measured.Count == 0) measured.Add(new MeasuredLine(0, false, 0, 0));
            return new TextMeasurement(maxLineWidth, measured.Count * lineHeight, lineHeight, measured);
        }
        finally
        {
            Com.Release(layout);
        }
    }

    public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
        float scale, TextAlignment align)
    {
        if (content.Length == 0) return null;
        var size = style.ScaledSize(typeScale);
        var lineHeight = style.ScaledLineHeight(typeScale);
        var format = FormatFor(size, lineHeight, style.Weight, style.Mono, style.Italic, style.Family,
            style.ScaledTracking(typeScale));

        var layout = Layout(content, format, maxWidth, 1_000_000f);
        void* cut = null;
        try
        {
            var lines = Lines(layout);
            var count = lines.Length;
            var shown = maxLines > 0 ? Math.Min(count, maxLines) : count;
            if (shown == 0) return null;

            var widthDp = 0f;
            for (var i = 0; i < shown; i++) widthDp = MathF.Max(widthDp, lines[i].Width);

            // A cut block draws its last line as CutLine makes it, the line Measure measured, and the
            // lines above it from a layout of the text they hold alone: the lines past the cut must
            // not exist, or their ascenders would draw into the pad the last line's descender needs.
            // The Mac draws only the shown CTLines; this is the same decision.
            if (shown < count)
            {
                var start = StartOf(lines, shown - 1);
                var line = CutLine(content, start, format, maxWidth);
                cut = (void*)line.Layout;
                Com.Release(layout);
                layout = null;
                if (shown > 1) layout = Layout(content[..start], format, maxWidth, 1_000_000f);
                widthDp = line.Width;
                for (var i = 0; i < shown - 1; i++) widthDp = MathF.Max(widthDp, lines[i].Width);
            }
            var above = cut is null ? shown : shown - 1;

            // DrawTextLayout puts down a layout's every line, so unlike the Mac and Android there is
            // no per-line x to set — DirectWrite's own alignment does the placing, inside the width
            // the layout is told to hold. That width is set explicitly: unconstrained text was laid
            // out in a 100_000dp box, and centring in THAT would put the glyphs off the bitmap.
            var blockDp = align.BlockWidth(widthDp, maxWidth);
            if (align != TextAlignment.Start)
            {
                Align(layout, blockDp, align);
                Align(cut, blockDp, align);
            }

            // The line box is the LAYOUT's; the ink is the FONT's, and it does not always fit — a
            // deep descender, an accent in any script. The overhang metrics say how far the ink
            // passes the box on each side, once the box is told how tall it is: the top is the first
            // line's, and the bottom the last line's, the cut one's where there is one.
            var overhangTop = 0f;
            var overhangBottom = 0f;
            // And past the right: a letter that leans over the next one, or a negative tracking, which takes the room after
            // the last letter as after every other. Read from the layout's box, which Start leaves wider than the block.
            var inkRight = blockDp;
            if (layout is not null)
            {
                var overhang = Overhang(layout, above * lineHeight);
                (overhangTop, overhangBottom) = (overhang.Top, overhang.Bottom);
                inkRight = MathF.Max(inkRight, DWrite.GetMaxWidth(layout) + overhang.Right);
            }
            if (cut is not null)
            {
                var overhang = Overhang(cut, lineHeight);
                if (layout is null) overhangTop = overhang.Top;
                overhangBottom = overhang.Bottom;
                inkRight = MathF.Max(inkRight, DWrite.GetMaxWidth(cut) + overhang.Right);
            }

            // ONE DP of guard on each side, not one pixel: antialiasing spreads in device pixels and
            // a dp is the unit the rest of the geometry speaks, so the margin holds at any scale.
            var guardPx = (int)MathF.Ceiling(scale);
            var padTopPx = (int)MathF.Ceiling(MathF.Max(0, overhangTop) * scale) + guardPx;
            var padDp = padTopPx / scale;
            var inkBottom = shown * lineHeight + MathF.Max(0, overhangBottom);

            var textPx = Math.Max(1, (int)MathF.Ceiling(blockDp * scale));
            var padRightPx = inkRight > blockDp ? Math.Max(0, (int)MathF.Ceiling(inkRight * scale) - textPx) + guardPx : 0;
            var pxWidth = textPx + padRightPx;
            var pxHeight = Math.Max(1,
                (int)MathF.Ceiling(MathF.Max(padDp + inkBottom, shown * lineHeight) * scale)) + guardPx;

            var drawn = layout;
            var drawnCut = cut;
            var cutTop = padDp + above * lineHeight;
            var raster = CoverageCanvas.DrawText(_d2d, _wic, pxWidth, pxHeight, padTopPx, content, lineHeight * scale, (target, brush) =>
            {
                var t = (void*)target;
                D2D.SetTextAntialiasMode(t, D2D.TextAntialiasModeGrayscale);
                D2D.SetTextRenderingParams(t, _renderingParams);
                var transform = D2D.Matrix3x2.Scale(scale, scale);
                D2D.SetTransform(t, &transform);
                if (drawn is not null)
                    D2D.DrawTextLayout(t, new D2D.Point2F(0, padDp), drawn, (void*)brush, D2D.DrawTextOptionsEnableColorFont);
                if (drawnCut is not null)
                    D2D.DrawTextLayout(t, new D2D.Point2F(0, cutTop), drawnCut, (void*)brush, D2D.DrawTextOptionsEnableColorFont);
            });
            return raster is null ? null : raster with { PadRight = padRightPx };
        }
        finally
        {
            if (layout is not null) Com.Release(layout);
            if (cut is not null) Com.Release(cut);
        }
    }

    /// <summary>Holds <paramref name="layout"/>'s lines to the block's width, aligned in it.</summary>
    private static void Align(void* layout, float blockDp, TextAlignment align)
    {
        if (layout is null) return;
        Com.Check(DWrite.SetMaxWidth(layout, blockDp), "layout width");
        Com.Check(DWrite.SetTextAlignment(layout, align == TextAlignment.Center
            ? DWrite.TextAlignmentCenter
            : DWrite.TextAlignmentTrailing), "text alignment");
    }

    /// <summary>How far <paramref name="layout"/>'s ink passes its box, once the box is
    /// <paramref name="height"/> tall.</summary>
    private static DWrite.OverhangMetrics Overhang(void* layout, float height)
    {
        Com.Check(DWrite.SetMaxHeight(layout, height), "layout height");
        DWrite.OverhangMetrics overhang;
        Com.Check(DWrite.GetOverhangMetrics(layout, &overhang), "overhang metrics");
        return overhang;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var format in _formats.Values)
        {
            if (format.Sign is not null) Com.Release(format.Sign);
            Com.Release(format.Handle);
        }
        _formats.Clear();
        foreach (var face in _shippedFaces.Values) Com.Release((void*)face.Collection);
        _shippedFaces.Clear();
        if (_memoryLoader is not null)
        {
            DWrite.UnregisterFontFileLoader(_factory, _memoryLoader);
            Com.Release(ref _memoryLoader);
        }
        if (_unjoined is not null) Com.Release(ref _unjoined);
        Com.Release(ref _factory5);
        Com.Release(_renderingParams);
        Com.Release(_collection);
        Com.Release(_wic);
        Com.Release(_d2d);
        Com.Release(_factory);
    }
}
