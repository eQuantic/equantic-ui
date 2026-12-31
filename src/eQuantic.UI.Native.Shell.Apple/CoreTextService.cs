using System.Runtime.InteropServices;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Apple;

/// <summary>
/// The W4 text service on macOS — CoreText/CoreGraphics, SYSTEM frameworks only (the zero
/// third-party rule): ONE engine serves both <see cref="ITextMeasurer"/> (layout line breaks) and
/// <see cref="ITextRasterizer"/> (A8 coverage rasters), so breaks agree by construction. Lines sit
/// on the STYLE's line-height grid (the layout contract), not the font's; the raster draws through
/// a scaled CTM, so wrapping happens in dp (identical to measuring) while pixels come out at
/// device scale. A weight is asked for as CoreText's own weight trait, so every one of the nine
/// draws as named (#1082). The glyphs of a color font, an emoji above all, keep their colours in pages
/// of their own (<see cref="ColorGlyphs"/>, #1073). v1 fence: a per-process CTFont cache.
/// </summary>
public sealed unsafe partial class CoreTextService : ITextMeasurer, ITextRasterizer
{
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string CoreTextLib = "/System/Library/Frameworks/CoreText.framework/CoreText";
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const uint Utf8 = 0x08000100;

    [StructLayout(LayoutKind.Sequential)]
    private struct CFRange
    {
        public long Location, Length;
    }

    [LibraryImport(CoreFoundation, StringMarshalling = StringMarshalling.Utf8)]
    private static partial IntPtr CFStringCreateWithCString(IntPtr alloc, string str, uint encoding);

    [LibraryImport(CoreFoundation)]
    private static partial void CFRelease(IntPtr cf);

    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFDictionaryCreateMutable(IntPtr alloc, long capacity, IntPtr keyCallbacks, IntPtr valueCallbacks);

    [LibraryImport(CoreFoundation)]
    private static partial void CFDictionarySetValue(IntPtr dict, IntPtr key, IntPtr value);

    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFAttributedStringCreate(IntPtr alloc, IntPtr str, IntPtr attributes);

    [LibraryImport(CoreFoundation)]
    private static partial long CFArrayGetCount(IntPtr array);

    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFArrayGetValueAtIndex(IntPtr array, long index);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFontCreateUIFontForLanguage(uint uiType, double size, IntPtr language);

    /// <summary>A copy of a font with the attributes of a descriptor laid over it: how the platform's own
    /// UI face is asked for a weight and a slant.</summary>
    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFontCreateCopyWithAttributes(IntPtr font, double size, IntPtr matrix, IntPtr attributes);

    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFNumberCreate(IntPtr allocator, nint type, ref double value);

    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFNumberCreate(IntPtr allocator, nint type, ref uint value);

    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFNumberCreate(IntPtr allocator, nint type, ref int value);

    // A face by FAMILY, asked as a question rather than a command. CTFontCreateWithName substitutes
    // silently when the name is unknown, and reading the family back does not settle it either:
    // asking for "JetBrainsMono NF" hands back "JetBrainsMono Nerd Font", which is the same font
    // under its canonical name. A descriptor MATCH answers null when nothing matches and a real
    // descriptor when something does, with no string for anyone to compare.
    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFontDescriptorCreateWithAttributes(IntPtr attributes);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFontDescriptorCreateMatchingFontDescriptor(IntPtr descriptor, IntPtr mandatoryAttributes);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFontCreateWithFontDescriptor(IntPtr descriptor, double size, IntPtr matrix);

    // A face the app SHIPS (#1055), read into a graphics font from the bytes its assembly holds and
    // opened from it directly (#1082): no family match reaches it, so it is never registered with the
    // font manager, where a name the machine already has could refuse it.
    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFDataCreate(IntPtr allocator, byte[] bytes, nint length);

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGDataProviderCreateWithCFData(IntPtr data);

    [LibraryImport(CoreGraphics)]
    private static partial void CGDataProviderRelease(IntPtr provider);

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGFontCreateWithDataProvider(IntPtr provider);

    [LibraryImport(CoreGraphics)]
    private static partial void CGFontRelease(IntPtr font);

    private static readonly ShippedFaces Shipped = new(Register);

    /// <summary>
    /// The face of each file the shell read, kept for the process: the font a family's text is set in is
    /// opened from the FILE that sets its weight and slant (ShippedFaces.FileFor), never matched by the
    /// weight CoreText reads from the files, which is not every file's weight (#1082).
    /// </summary>
    private static readonly Dictionary<FontFile, IntPtr> GraphicsFonts = new();

    private static readonly Lock GraphicsFontsGate = new();

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFontCreateWithGraphicsFont(IntPtr graphicsFont, double size, IntPtr matrix, IntPtr attributes);

    private static bool Register(FontFile file, byte[] bytes)
    {
        var data = CFDataCreate(IntPtr.Zero, bytes, bytes.Length);
        if (data == IntPtr.Zero) return false;
        var provider = CGDataProviderCreateWithCFData(data);
        var font = provider == IntPtr.Zero ? IntPtr.Zero : CGFontCreateWithDataProvider(provider);
        var kept = false;
        try
        {
            if (font == IntPtr.Zero) return false;
            lock (GraphicsFontsGate) kept = GraphicsFonts.TryAdd(file, font);
            return true;
        }
        finally
        {
            if (font != IntPtr.Zero && !kept) CGFontRelease(font);
            if (provider != IntPtr.Zero) CGDataProviderRelease(provider);
            CFRelease(data);
        }
    }

    /// <summary>
    /// The font a family that ships files sets text in at <paramref name="weight"/>, upright or
    /// <paramref name="italic"/>: opened from the one file that sets them, or null when its files could
    /// not all be read, which is reported and falls back, the family resolving from them WHOLE or not at
    /// all. A variable file is opened at the weight on its axis: opened as it is, it sets every weight at
    /// its default instance.
    /// </summary>
    private static IntPtr? Shipping(FontFamily family, float size, FontWeight weight, bool italic)
    {
        if (!Shipped.Register(family) || ShippedFaces.FileFor(family, weight, italic) is not { } file)
        {
            FaceResolution.Missing(family.Name);
            return null;
        }
        IntPtr graphics;
        lock (GraphicsFontsGate) graphics = GraphicsFonts.GetValueOrDefault(file);
        var variation = file.MinWeight < file.MaxWeight ? Variation(Math.Clamp((int)weight, file.MinWeight, file.MaxWeight)) : IntPtr.Zero;
        try
        {
            var font = graphics == IntPtr.Zero ? IntPtr.Zero : CTFontCreateWithGraphicsFont(graphics, size, IntPtr.Zero, variation);
            if (font != IntPtr.Zero) return font;
            FaceResolution.Missing(family.Name);
            return null;
        }
        finally
        {
            if (variation != IntPtr.Zero) CFRelease(variation);
        }
    }

    /// <summary>
    /// A descriptor that sets a variable face's <c>wght</c> axis at <paramref name="weight"/>, the number
    /// a weight is on an OpenType axis (caller releases).
    /// </summary>
    private static IntPtr Variation(int weight)
    {
        var axes = CFDictionaryCreateMutable(IntPtr.Zero, 1, KeyCallbacks, ValueCallbacks);
        var tag = 0x77676874; // 'wght'
        var axis = CFNumberCreate(IntPtr.Zero, 9 /* kCFNumberIntType */, ref tag);
        double at = weight;
        var value = CFNumberCreate(IntPtr.Zero, 13 /* kCFNumberDoubleType */, ref at);
        CFDictionarySetValue(axes, axis, value);
        CFRelease(axis);
        CFRelease(value);
        var attributes = CFDictionaryCreateMutable(IntPtr.Zero, 1, KeyCallbacks, ValueCallbacks);
        CFDictionarySetValue(attributes, FontVariationAttribute, axes);
        CFRelease(axes);
        var descriptor = CTFontDescriptorCreateWithAttributes(attributes);
        CFRelease(attributes);
        return descriptor;
    }

    /// <summary>The INK box of a line — what the glyphs actually cover, which is not the font's
    /// declared ascent/descent: a deep 'g' tail, an accent or a swash all pass beyond it. A null
    /// context is legal and gives the default text matrix, which is what we draw with.</summary>
    [LibraryImport(CoreTextLib)]
    private static partial CGRect CTLineGetImageBounds(IntPtr line, IntPtr context);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFramesetterCreateWithAttributedString(IntPtr attributed);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFramesetterCreateFrame(IntPtr framesetter, CFRange range, IntPtr path, IntPtr attributes);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTFrameGetLines(IntPtr frame);

    [LibraryImport(CoreTextLib)]
    private static partial double CTLineGetTypographicBounds(IntPtr line, out double ascent, out double descent, out double leading);

    [LibraryImport(CoreTextLib)]
    private static partial void CTLineDraw(IntPtr line, IntPtr context);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTLineCreateWithAttributedString(IntPtr attributed);

    /// <summary>A line's runs, one font each: a character the text's own font has no glyph for is in a run of the font
    /// CoreText found it in, which is how an emoji reaches Apple Color Emoji.</summary>
    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTLineGetGlyphRuns(IntPtr line);

    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTRunGetAttributes(IntPtr run);

    /// <summary>Draws a run where its line puts it, from the context's text position; an empty range is all of it.</summary>
    [LibraryImport(CoreTextLib)]
    private static partial void CTRunDraw(IntPtr run, IntPtr context, CFRange range);

    /// <summary>The box of a run's ink from its line's origin, in dp.</summary>
    [LibraryImport(CoreTextLib)]
    private static partial CGRect CTRunGetImageBounds(IntPtr run, IntPtr context, CFRange range);

    [LibraryImport(CoreTextLib)]
    private static partial uint CTFontGetSymbolicTraits(IntPtr font);

    [LibraryImport(CoreFoundation)]
    private static partial IntPtr CFDictionaryGetValue(IntPtr dictionary, IntPtr key);

    /// <summary>Where in the source string a laid-out line begins — the only way to know what the
    /// frame put on the lines BELOW the last one shown.</summary>
    [LibraryImport(CoreTextLib)]
    private static partial CFRange CTLineGetStringRange(IntPtr line);

    /// <summary>
    /// CoreText's own truncation. The token is the line drawn in place of what was dropped, and
    /// answering NULL means the width could not hold even the token.
    /// </summary>
    [LibraryImport(CoreTextLib)]
    private static partial IntPtr CTLineCreateTruncatedLine(
        IntPtr line, double width, CTLineTruncationType type, IntPtr token);

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGPathCreateWithRect(CGRect rect, IntPtr transform);

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGPathRelease(IntPtr path);

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGBitmapContextCreate(IntPtr data, nuint width, nuint height,
        nuint bitsPerComponent, nuint bytesPerRow, IntPtr colorSpace, uint bitmapInfo);

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGBitmapContextGetData(IntPtr context);

    [LibraryImport(CoreGraphics)]
    private static partial void CGContextRelease(IntPtr context);

    [LibraryImport(CoreGraphics)]
    private static partial void CGContextScaleCTM(IntPtr context, double sx, double sy);

    [LibraryImport(CoreGraphics)]
    private static partial void CGContextSetTextPosition(IntPtr context, double x, double y);

    [LibraryImport(CoreGraphics)]
    private static partial void CGContextSetRGBFillColor(IntPtr context, double red, double green, double blue, double alpha);

    [LibraryImport(CoreGraphics)]
    private static partial void CGContextSetShouldSmoothFonts(IntPtr context, [MarshalAs(UnmanagedType.I1)] bool smooth);

    [LibraryImport(CoreGraphics)]
    private static partial IntPtr CGColorSpaceCreateWithName(IntPtr name);

    [LibraryImport("/usr/lib/libSystem.B.dylib", StringMarshalling = StringMarshalling.Utf8)]
    private static partial IntPtr dlopen(string path, int mode);

    [LibraryImport("/usr/lib/libSystem.B.dylib", StringMarshalling = StringMarshalling.Utf8)]
    private static partial IntPtr dlsym(IntPtr handle, string symbol);

    private static readonly IntPtr FontAttributeName = LoadGlobal(CoreTextLib, "kCTFontAttributeName");
    // The space after every character, in points: a type style's tracking (#2584), which the web writes as
    // letter-spacing. Set in the attributes every line of a block is built from, the truncated last one included.
    // The TRACKING attribute and not the kern: a tracked run takes no optional ligature, as in CSS, where the kern leaves
    // them joined. Measured on "office" in Helvetica Neue at 2 points: the kern kept its ligature and added 8, for 4
    // glyphs, and the tracking drew six letters and added 12.
    private static readonly IntPtr TrackingAttributeName = LoadGlobal(CoreTextLib, "kCTTrackingAttributeName");
    // The ink is the CONTEXT's fill colour, so a glyph can be drawn in white and in black and what it draws in the ink
    // told from the colours it has of its own (#1073). An alpha-only context keeps coverage whatever the colour.
    private static readonly IntPtr ForegroundFromContextAttributeName = LoadGlobal(CoreTextLib, "kCTForegroundColorFromContextAttributeName");
    private static readonly IntPtr BooleanTrue = LoadGlobal(CoreFoundation, "kCFBooleanTrue");
    private static readonly IntPtr Srgb = CGColorSpaceCreateWithName(LoadGlobal(CoreGraphics, "kCGColorSpaceSRGB"));
    private static readonly IntPtr FontFamilyNameAttribute = LoadGlobal(CoreTextLib, "kCTFontFamilyNameAttribute");
    private static readonly IntPtr FontTraitsAttribute = LoadGlobal(CoreTextLib, "kCTFontTraitsAttribute");
    private static readonly IntPtr FontWeightTrait = LoadGlobal(CoreTextLib, "kCTFontWeightTrait");
    private static readonly IntPtr FontSymbolicTrait = LoadGlobal(CoreTextLib, "kCTFontSymbolicTrait");
    private static readonly IntPtr FontVariationAttribute = LoadGlobal(CoreTextLib, "kCTFontVariationAttribute");
    private static readonly IntPtr KeyCallbacks = LoadGlobalAddress(CoreFoundation, "kCFTypeDictionaryKeyCallBacks");
    private static readonly IntPtr ValueCallbacks = LoadGlobalAddress(CoreFoundation, "kCFTypeDictionaryValueCallBacks");

    /// <summary>What a framework's exported constant points at, a CFString as a rule.</summary>
    internal static IntPtr LoadGlobal(string library, string symbol)
    {
        var address = LoadGlobalAddress(library, symbol);
        return address == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(address);
    }

    private static IntPtr LoadGlobalAddress(string library, string symbol) =>
        dlsym(dlopen(library, 2), symbol);

    private readonly Dictionary<(float Size, FontWeight Weight, bool Mono, bool Italic, FontFamily? Family), IntPtr> _fonts = new();

    private IntPtr FontFor(float size, FontWeight weight, bool mono, bool italic, FontFamily? family = null)
    {
        if (_fonts.TryGetValue((size, weight, mono, italic, family), out var cached)) return cached;

        // A family that ships files is set in the file of its weight and slant. One the machine has is
        // MATCHED with its weight and its slant, so the face of the family nearest them is handed back.
        var font = (family is { Files.Count: > 0 } ? Shipping(family, size, weight, italic) : Named(family, size, weight, italic))
            ?? PlatformFace(size, weight, mono, italic);
        _fonts[(size, weight, mono, italic, family)] = font; // per-process cache (the documented lifetime fence)
        return font;
    }

    /// <summary>
    /// The platform's own face at <paramref name="weight"/>, upright or italic. kCTFontUIFontUserFixedPitch
    /// is the system's own MONOSPACED face (SF Mono on a modern Mac), the one every native editor uses:
    /// asking the OS for it beats naming a family that may not be installed, which is why it stays the
    /// default when none is named. The weight and the slant are laid over it in one copy, the way a
    /// named family is matched with both: two copies in sequence would each start from the face the OS
    /// handed back and drop what the other asked for.
    /// </summary>
    private static IntPtr PlatformFace(float size, FontWeight weight, bool mono, bool italic)
    {
        var font = CTFontCreateUIFontForLanguage(
            mono ? 1u /* kCTFontUIFontUserFixedPitch */ : 2u /* kCTFontUIFontSystem */,
            size, IntPtr.Zero);
        if (weight == FontWeight.Regular && !italic) return font;
        var attributes = CFDictionaryCreateMutable(IntPtr.Zero, 1, KeyCallbacks, ValueCallbacks);
        var traits = Traits(weight, italic);
        CFDictionarySetValue(attributes, FontTraitsAttribute, traits);
        var descriptor = CTFontDescriptorCreateWithAttributes(attributes);
        try
        {
            // A face with no italic cut answers with its upright, which is the honest fallback: a
            // synthesised slant would measure differently than it draws.
            var copy = descriptor == IntPtr.Zero ? IntPtr.Zero : CTFontCreateCopyWithAttributes(font, size, IntPtr.Zero, descriptor);
            if (copy == IntPtr.Zero) return font;
            CFRelease(font);
            return copy;
        }
        finally
        {
            if (descriptor != IntPtr.Zero) CFRelease(descriptor);
            CFRelease(traits);
            CFRelease(attributes);
        }
    }

    /// <summary>
    /// The traits a face is asked for: the weight in CoreText's own scale, and the italic as the
    /// symbolic trait it is (caller releases).
    /// </summary>
    private static IntPtr Traits(FontWeight weight, bool italic)
    {
        var traits = CFDictionaryCreateMutable(IntPtr.Zero, 2, KeyCallbacks, ValueCallbacks);
        var scaled = CoreTextWeights.Scale((int)weight);
        var weightNumber = CFNumberCreate(IntPtr.Zero, 13 /* kCFNumberDoubleType */, ref scaled);
        CFDictionarySetValue(traits, FontWeightTrait, weightNumber);
        CFRelease(weightNumber);
        if (italic)
        {
            var symbolic = 1u << 0; // kCTFontTraitItalic
            var symbolicNumber = CFNumberCreate(IntPtr.Zero, 3 /* kCFNumberSInt32Type */, ref symbolic);
            CFDictionarySetValue(traits, FontSymbolicTrait, symbolicNumber);
            CFRelease(symbolicNumber);
        }
        return traits;
    }

    /// <summary>
    /// The face the app NAMED, or null to fall through to the platform's own. CoreText hands back a
    /// substitute rather than nothing when the family is unknown, so the family is read back and
    /// compared: a non-null return proves a font, not the right one.
    /// </summary>
    private static IntPtr? Named(FontFamily? family, float size, FontWeight weight, bool italic)
    {
        if (family is not { Name.Length: > 0 }) return null;

        var name = CFStringCreateWithCString(IntPtr.Zero, family.Name, Utf8);
        if (name == IntPtr.Zero) return null;
        var attributes = CFDictionaryCreateMutable(IntPtr.Zero, 2, KeyCallbacks, ValueCallbacks);
        var traits = Traits(weight, italic);
        try
        {
            CFDictionarySetValue(attributes, FontFamilyNameAttribute, name);
            CFDictionarySetValue(attributes, FontTraitsAttribute, traits);
            var wanted = CTFontDescriptorCreateWithAttributes(attributes);
            if (wanted == IntPtr.Zero) { FaceResolution.Missing(family.Name); return null; }
            try
            {
                // No mandatory-attribute set, and that is measured rather than assumed: the matcher
                // answers null for a family the machine does not have (IBM Plex Sans here) and a
                // descriptor for one it does, including when the canonical name differs from the one
                // asked for ("JetBrainsMono NF" matches "JetBrainsMono Nerd Font").
                var matched = CTFontDescriptorCreateMatchingFontDescriptor(wanted, IntPtr.Zero);
                if (matched == IntPtr.Zero) { FaceResolution.Missing(family.Name); return null; }
                try
                {
                    return CTFontCreateWithFontDescriptor(matched, size, IntPtr.Zero);
                }
                finally
                {
                    CFRelease(matched);
                }
            }
            finally
            {
                CFRelease(wanted);
            }
        }
        finally
        {
            CFRelease(traits);
            CFRelease(attributes);
            CFRelease(name);
        }
    }

    /// <summary>The framesetter + laid-out frame for a block (caller releases all three handles).</summary>
    private (IntPtr Framesetter, IntPtr Frame, IntPtr Path, IntPtr Attributed, IntPtr CfText, IntPtr Dict)
        Layout(string content, float fontSize, FontWeight weight, float maxWidth, bool mono, bool italic,
            FontFamily? family, float tracking)
    {
        var cfText = CFStringCreateWithCString(IntPtr.Zero, content.Length == 0 ? " " : content, Utf8);
        var dict = CFDictionaryCreateMutable(IntPtr.Zero, 3, KeyCallbacks, ValueCallbacks);
        CFDictionarySetValue(dict, FontAttributeName, FontFor(fontSize, weight, mono, italic, family));
        CFDictionarySetValue(dict, ForegroundFromContextAttributeName, BooleanTrue);
        if (tracking != 0)
        {
            double points = tracking;
            var number = CFNumberCreate(IntPtr.Zero, 13 /* kCFNumberDoubleType */, ref points);
            CFDictionarySetValue(dict, TrackingAttributeName, number);
            CFRelease(number);
        }
        var attributed = CFAttributedStringCreate(IntPtr.Zero, cfText, dict);
        var framesetter = CTFramesetterCreateWithAttributedString(attributed);
        var width = float.IsFinite(maxWidth) && maxWidth > 0 ? maxWidth : 100_000f;
        var path = CGPathCreateWithRect(new CGRect(0, 0, width, 1_000_000), IntPtr.Zero);
        var frame = CTFramesetterCreateFrame(framesetter, default, path, IntPtr.Zero);
        return (framesetter, frame, path, attributed, cfText, dict);
    }

    private static void ReleaseLayout((IntPtr Framesetter, IntPtr Frame, IntPtr Path, IntPtr Attributed, IntPtr CfText, IntPtr Dict) l)
    {
        CFRelease(l.Frame);
        CGPathRelease(l.Path);
        CFRelease(l.Framesetter);
        CFRelease(l.Attributed);
        CFRelease(l.Dict);
        CFRelease(l.CfText);
    }

    /// <summary>
    /// The line at <paramref name="index"/>, truncated by CORETEXT when it is the last one shown and
    /// more were laid out.
    ///
    /// <para>
    /// One helper because `Measure` and `Rasterize` both call it, which is what makes the width the
    /// measurer reports and the glyphs the rasterizer draws the same line rather than two opinions
    /// about one. It is the arrangement Flutter gets by handing `ellipsis` to the paragraph style:
    /// the shaper applies it during layout, so the reported width already includes it.
    /// </para>
    ///
    /// <para>
    /// Before this, neither asked. Both took the first N lines of a frame laid out without any
    /// truncation, so a cut line reported the width of the CUT — and the contract has promised "with
    /// a trailing ellipsis" since it was written. The mark was Android's alone, and only because its
    /// rasterizer rebuilds strings and had to put back what the platform would have drawn.
    /// </para>
    ///
    /// <para>
    /// The caller owns the returned line only when <c>Owned</c> is true: a frame's own lines belong
    /// to the frame, a truncated one is created +1.
    /// </para>
    /// </summary>
    private (IntPtr Line, bool Owned) LineAt(
        string content, IntPtr ctLines, int index, int shown, int count, float maxWidth,
        IntPtr fontAttributes)
    {
        var line = CFArrayGetValueAtIndex(ctLines, index);
        // Only the LAST shown line is cut, and only when the frame had more to give.
        if (index != shown - 1 || shown >= count || !float.IsFinite(maxWidth) || maxWidth <= 0)
            return (line, false);

        // THE LINE THE FRAME GAVE ALREADY FITS, so truncating IT does nothing. Measured before this
        // comment existed: a cut line reported 138.27 in a 160 box where the mark is 11.84 wide,
        // which is the natural wrap point untouched. CoreText can only put a mark on a line that
        // OVERFLOWS, so the last shown line is rebuilt from where it starts onward and THAT is
        // truncated. The rebuild is the feature; the truncation call on its own
        // was a no-op wearing the shape of a fix, and the first version of this method shipped it.
        var range = CTLineGetStringRange(line);
        var start = (int)range.Location;
        if (start < 0 || start >= content.Length) return (line, false);

        // ...to the end of its own PARAGRAPH, never of the content (#2174). A line that ends at a hard
        // break ends its paragraph: the rest of that paragraph fit, so the frame's line is drawn as it
        // is, with no mark, as the web, Android and DirectWrite's CutLine (#2165) draw it. Rebuilt to the
        // end of the content, "short\nsecond" ran the next paragraph into it and drew "shortsec…".
        var end = Math.Min(content.Length, start + (int)range.Length);
        if (end > start && HardBreak.Is(content[end - 1])) return (line, false);
        var paragraphEnd = HardBreak.Next(content, end);

        var rest = BuildLine(content[start..paragraphEnd], fontAttributes);
        if (rest == IntPtr.Zero) return (line, false);
        var token = BuildLine(ELLIPSIS, fontAttributes);
        try
        {
            if (token == IntPtr.Zero) return (line, false);
            var truncated = CTLineCreateTruncatedLine(rest, maxWidth, CTLineTruncationType.End, token);
            // NULL means the width could not hold even the token — keep the frame's line rather than
            // drawing nothing, which is what a reader would rather have.
            return truncated == IntPtr.Zero ? (line, false) : (truncated, true);
        }
        finally
        {
            if (token != IntPtr.Zero) CFRelease(token);
            CFRelease(rest);
        }
    }

    /// <summary>
    /// <c>CTLineTruncationType</c>, transcribed from <c>CTLine.h</c> — which is the point of writing
    /// it out. This shipped as a bare <c>2</c> with a comment calling it <c>kCTLineTruncationEnd</c>,
    /// and 2 is <c>Middle</c>: macOS cut the middle out of every truncated label while the web cut
    /// the end, for one release. A literal with a comment beside it is indistinguishable from a
    /// literal with the WRONG comment beside it, and nothing in the signature could tell them apart.
    /// </summary>
    private enum CTLineTruncationType : uint
    {
        /// <summary>Drop the beginning, keep the end.</summary>
        Start = 0,
        /// <summary>Drop the end, keep the beginning — a trailing ellipsis, which is what
        /// <c>ITextMeasurer.Measure</c> promises and what the web realizer draws.</summary>
        End = 1,
        /// <summary>Drop the middle, keep both ends. Defensible for a file path; not what is asked
        /// for here, and not what the other realizer does.</summary>
        Middle = 2,
    }

    private const string ELLIPSIS = "\u2026";

    /// <summary>One line from a string, in the attributes the paragraph is already using. The
    /// ellipsis token uses it too: a mark in another face would be the one glyph on screen that did
    /// not belong to the text it stands for.</summary>
    private static IntPtr BuildLine(string text, IntPtr fontAttributes)
    {
        var cf = CFStringCreateWithCString(IntPtr.Zero, text.Length == 0 ? " " : text, Utf8);
        if (cf == IntPtr.Zero) return IntPtr.Zero;
        try
        {
            var attributed = CFAttributedStringCreate(IntPtr.Zero, cf, fontAttributes);
            if (attributed == IntPtr.Zero) return IntPtr.Zero;
            try
            {
                return CTLineCreateWithAttributedString(attributed);
            }
            finally
            {
                CFRelease(attributed);
            }
        }
        finally
        {
            CFRelease(cf);
        }
    }


    public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
    {
        var size = style.ScaledSize(typeScale);
        var lineHeight = style.ScaledLineHeight(typeScale);
        var layout = Layout(content, size, style.Weight, maxWidth, style.Mono, style.Italic, style.Family,
            style.ScaledTracking(typeScale));
        try
        {
            var ctLines = CTFrameGetLines(layout.Frame);
            var count = (int)CFArrayGetCount(ctLines);
            var shown = maxLines > 0 ? Math.Min(count, maxLines) : count;
            var lines = new List<MeasuredLine>(Math.Max(1, shown));
            var maxLineWidth = 0f;
            for (var i = 0; i < shown; i++)
            {
                var (line, owned) = LineAt(content, ctLines, i, shown, count, maxWidth, layout.Dict);
                try
                {
                    var width = (float)CTLineGetTypographicBounds(line, out _, out _, out _);
                    if (content.Length == 0) width = 0;
                    // The flag follows what HAPPENED, not what was asked for. `owned` is true only
                    // when CoreText actually produced a truncated line; when the width could not
                    // hold even the ellipsis it hands back nothing and the frame's own line is
                    // drawn, with no mark on it. Reporting `Ellipsized` there would have the flag
                    // and the glyphs contradict each other at exactly the widths where a reader is
                    // most likely to notice. Found in review.
                    var range = CTLineGetStringRange(CFArrayGetValueAtIndex(ctLines, i));
                    var start = Math.Min((int)range.Location, content.Length);
                    lines.Add(new MeasuredLine(width, Ellipsized: owned, start,
                        owned ? HardBreak.Next(content, start) : HardBreak.Before(content, start, start + (int)range.Length)));
                    maxLineWidth = MathF.Max(maxLineWidth, width);
                }
                finally
                {
                    if (owned) CFRelease(line);
                }
            }
            // CoreText lays no line out after the break a text ends in, where a caret stands, and every other
            // measurer does.
            if (lines.Count == 0 || (maxLines <= 0 || count < maxLines) && content.Length > 0 && HardBreak.Is(content[^1]))
                lines.Add(new MeasuredLine(0, false, content.Length, content.Length));
            return new TextMeasurement(maxLineWidth, lines.Count * lineHeight, lineHeight, lines);
        }
        finally
        {
            ReleaseLayout(layout);
        }
    }

    public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
        float scale, TextAlignment align)
    {
        if (content.Length == 0) return null;
        var size = style.ScaledSize(typeScale);
        var lineHeight = style.ScaledLineHeight(typeScale);
        var layout = Layout(content, size, style.Weight, maxWidth, style.Mono, style.Italic, style.Family,
            style.ScaledTracking(typeScale));
        // A truncated line is created +1 and must outlive the drawing, so it is released with the
        // layout rather than at the end of the loop that made it.
        var truncated = new List<IntPtr>(1);
        try
        {
            var ctLines = CTFrameGetLines(layout.Frame);
            var count = (int)CFArrayGetCount(ctLines);
            var shown = maxLines > 0 ? Math.Min(count, maxLines) : count;
            if (shown == 0) return null;

            var widthDp = 0f;
            var metrics = new (IntPtr Line, float Ascent, float Descent, float Width)[shown];
            // Where each line's ink reaches, in dp from the block's top: the room its colours are drawn in.
            var reach = new (float Top, float Bottom)[shown];
            for (var i = 0; i < shown; i++)
            {
                var (line, owned) = LineAt(content, ctLines, i, shown, count, maxWidth, layout.Dict);
                if (owned) truncated.Add(line);
                var w = (float)CTLineGetTypographicBounds(line, out var ascent, out var descent, out _);
                metrics[i] = (line, (float)ascent, (float)descent, w);
                widthDp = MathF.Max(widthDp, w);
            }

            // Every line is drawn by hand below, so alignment is an x per line rather than a
            // paragraph style: CoreText's own placement lives in the frame's line origins, which
            // this loop does not read. The block is the box when there is one to align inside and
            // the longest line when there is not.
            var blockDp = align.BlockWidth(widthDp, maxWidth);

            // The line box is the LAYOUT's; the ink is the FONT's, and it does not always fit —
            // a 17dp glyph in a 16dp line has its descender outside, and every accent in every
            // script is a second way to overflow. So the bitmap grows to hold the ink and reports
            // how far it grew UPWARD; clipping the 'g' off "Large" is not an option a text
            // rasterizer gets to take.
            // Where the INK actually starts and ends, line by line, against the line-box grid.
            // The image bounds — not the typographic ones: a font's declared descent is a promise
            // about the LINE, and glyph outlines are free to break it.
            var inkTop = 0f;
            var inkBottom = shown * lineHeight;
            var inkRight = blockDp;
            for (var i = 0; i < shown; i++)
            {
                var image = CTLineGetImageBounds(metrics[i].Line, IntPtr.Zero);
                // CG is bottom-up around the baseline: Y is the ink's lowest point (negative for
                // a descender), Y+Height its highest.
                var above = MathF.Max(metrics[i].Ascent, (float)(image.Y + image.Height));
                var below = MathF.Max(metrics[i].Descent, (float)-image.Y);
                var baseline = i * lineHeight
                    + (lineHeight - (metrics[i].Ascent + metrics[i].Descent)) / 2 + metrics[i].Ascent;
                reach[i] = (baseline - above, baseline + below);
                inkTop = MathF.Min(inkTop, baseline - above);
                inkBottom = MathF.Max(inkBottom, baseline + below);
                // Past the advance too: a "k" leans over the letter after it, and a negative tracking takes the room after
                // the last letter as after every other. A line of spaces has no ink, and no place for it either.
                if (image.Width > 0)
                    inkRight = MathF.Max(inkRight, align.Offset(blockDp, metrics[i].Width) + (float)(image.X + image.Width));
            }
            // Rounded UP in DEVICE pixels — a fraction of a dp is still a row of glyph on screen,
            // and one extra row absorbs the antialiasing at the edge.
            // The guard is ONE DP on each side, not one pixel: antialiasing spreads in device
            // pixels and a dp is the unit the rest of the geometry speaks, so the margin holds at
            // any render scale.
            var guardPx = (int)MathF.Ceiling(scale);
            var padTopPx = (int)MathF.Ceiling(MathF.Max(0, -inkTop) * scale) + guardPx;
            var padDp = padTopPx / scale;

            // The bitmap ends where the INK ends, measured from the padded top — deriving the
            // bottom from a second rounded pad left the last row of the descender outside by a
            // fraction of a pixel, which is exactly enough to cut a 'g'.
            var textPx = Math.Max(1, (int)MathF.Ceiling(blockDp * scale));
            var padRightPx = inkRight > blockDp ? Math.Max(0, (int)MathF.Ceiling(inkRight * scale) - textPx) + guardPx : 0;
            var pxWidth = textPx + padRightPx;
            var pxHeight = Math.Max(1,
                (int)MathF.Ceiling(MathF.Max(padDp + inkBottom, shown * lineHeight) * scale)) + guardPx;

            // Alpha-only bitmap; the CTM scales dp → device px, so positioning stays in dp.
            var context = CGBitmapContextCreate(IntPtr.Zero, (nuint)pxWidth, (nuint)pxHeight,
                8, (nuint)pxWidth, IntPtr.Zero, 7 /* kCGImageAlphaOnly */);
            if (context == IntPtr.Zero) return null;
            List<int>? colored = null;
            try
            {
                CGContextScaleCTM(context, scale, scale);
                for (var i = 0; i < shown; i++)
                {
                    var (x, baseline) = (align.Offset(blockDp, metrics[i].Width), pxHeight / scale - BaselineFromTop(i));
                    if (HasColorGlyphs(metrics[i].Line))
                    {
                        // Its letters are drawn here as any others are, so they weigh the same beside an emoji.
                        foreach (var run in Runs(metrics[i].Line, colored: false)) DrawRun(run, context, x, baseline);
                        (colored ??= []).Add(i);
                        continue;
                    }
                    CGContextSetTextPosition(context, x, baseline);
                    CTLineDraw(metrics[i].Line, context);
                }

                var data = CGBitmapContextGetData(context);
                if (data == IntPtr.Zero) return null;
                var alpha = new byte[pxWidth * pxHeight];
                Marshal.Copy(data, alpha, 0, alpha.Length);
                if (colored is null) return new TextRaster(pxWidth, pxHeight, alpha, padTopPx, padRightPx);

                // The glyphs with colours of their own, a line at a time, in bitmaps no larger than their ink.
                var pages = new List<ColorGlyphPage>(colored.Count);
                foreach (var i in colored)
                {
                    var top = Math.Max(0, (int)MathF.Floor((padDp + reach[i].Top) * scale) - guardPx);
                    var bottom = Math.Min(pxHeight, (int)MathF.Ceiling((padDp + reach[i].Bottom) * scale) + guardPx);
                    if (!DrawInColors(metrics[i].Line, pxWidth, top, bottom - top, scale,
                            align.Offset(blockDp, metrics[i].Width), bottom / scale - BaselineFromTop(i), alpha, pages))
                        return null;
                }
                return new TextRaster(pxWidth, pxHeight, alpha, padTopPx, padRightPx, pages.Count > 0 ? pages : null);
            }
            finally
            {
                CGContextRelease(context);
            }

            // Center the glyph run on OUR line-height grid; CG is bottom-up.
            float BaselineFromTop(int i) => padDp + i * lineHeight
                + (lineHeight - (metrics[i].Ascent + metrics[i].Descent)) / 2 + metrics[i].Ascent;
        }
        finally
        {
            foreach (var line in truncated) CFRelease(line);
            ReleaseLayout(layout);
        }
    }

    /// <summary>Whether a line holds a run of a color font, whose glyphs may have colours of their own (#1073).</summary>
    private static bool HasColorGlyphs(IntPtr line)
    {
        var runs = CTLineGetGlyphRuns(line);
        for (long i = 0, count = CFArrayGetCount(runs); i < count; i++)
            if (IsColored(CFArrayGetValueAtIndex(runs, i)))
                return true;
        return false;
    }

    /// <summary>A line's runs of a color font, or the others, from left to right.</summary>
    private static List<IntPtr> Runs(IntPtr line, bool colored)
    {
        var runs = CTLineGetGlyphRuns(line);
        var answer = new List<IntPtr>();
        for (long i = 0, count = CFArrayGetCount(runs); i < count; i++)
            if (CFArrayGetValueAtIndex(runs, i) is var run && IsColored(run) == colored)
                answer.Add(run);
        return answer;
    }

    private static bool IsColored(IntPtr run)
    {
        const uint colorGlyphs = 1u << 13; // kCTFontTraitColorGlyphs
        var font = CFDictionaryGetValue(CTRunGetAttributes(run), FontAttributeName);
        return font != IntPtr.Zero && (CTFontGetSymbolicTraits(font) & colorGlyphs) != 0;
    }

    private static void DrawRun(IntPtr run, IntPtr context, float x, float baseline)
    {
        CGContextSetTextPosition(context, x, baseline);
        CTRunDraw(run, context, default);
    }

    /// <summary>
    /// A line's glyphs of a color font: drawn in white and in black over nothing, and split into what they draw in the ink,
    /// laid over <paramref name="coverage"/>, and the pages of their colours (<see cref="ColorGlyphs"/>). The bitmaps hold
    /// the raster's rows from <paramref name="top"/>, <paramref name="height"/> of them, and the columns of the runs that
    /// stand near one another, so a long line with an emoji at each end holds two emoji of pixels while it is made and not
    /// two lines. False when the platform gave no bitmap.
    /// </summary>
    private static bool DrawInColors(IntPtr line, int width, int top, int height, float scale, float x, float baseline,
        byte[] coverage, List<ColorGlyphPage> pages)
    {
        if (height <= 0) return true;
        var near = new List<IntPtr>();
        var (left, right) = (0, 0);
        foreach (var run in Runs(line, colored: true))
        {
            var ink = CTRunGetImageBounds(run, IntPtr.Zero, default);
            if (ink.Width <= 0) continue;
            // A pixel past the ink on each side, for the antialiasing.
            var from = Math.Clamp((int)MathF.Floor((x + (float)ink.X) * scale) - 1, 0, width);
            var to = Math.Clamp((int)MathF.Ceiling((x + (float)(ink.X + ink.Width)) * scale) + 1, 0, width);
            if (near.Count > 0 && from - right > height)
            {
                if (!Draw()) return false;
                near.Clear();
            }
            (left, right) = near.Count == 0 ? (from, to) : (Math.Min(left, from), Math.Max(right, to));
            near.Add(run);
        }
        return near.Count == 0 || Draw();

        bool Draw()
        {
            var columns = right - left;
            if (columns <= 0) return true;
            var inWhite = ColorContext(near, columns, height, scale, x - left / scale, baseline, 1);
            var inBlack = ColorContext(near, columns, height, scale, x - left / scale, baseline, 0);
            try
            {
                if (inWhite == IntPtr.Zero || inBlack == IntPtr.Zero) return false;
                var white = CGBitmapContextGetData(inWhite);
                var black = CGBitmapContextGetData(inBlack);
                if (white == IntPtr.Zero || black == IntPtr.Zero) return false;
                var length = columns * height * 4;
                ColorGlyphs.Separate(new ReadOnlySpan<byte>((void*)white, length), new ReadOnlySpan<byte>((void*)black, length),
                    columns, height, left, top, coverage, width, pages);
                return true;
            }
            finally
            {
                if (inWhite != IntPtr.Zero) CGContextRelease(inWhite);
                if (inBlack != IntPtr.Zero) CGContextRelease(inBlack);
            }
        }
    }

    /// <summary>A premultiplied RGBA bitmap with <paramref name="runs"/> drawn in an ink of <paramref name="shade"/>, 1 white
    /// and 0 black (caller releases), their line <paramref name="x"/> dp from the left and its baseline
    /// <paramref name="baseline"/> dp from the bottom.</summary>
    private static IntPtr ColorContext(List<IntPtr> runs, int width, int height, float scale, float x, float baseline, double shade)
    {
        var context = CGBitmapContextCreate(IntPtr.Zero, (nuint)width, (nuint)height, 8, (nuint)width * 4, Srgb,
            1 /* kCGImageAlphaPremultipliedLast */);
        if (context == IntPtr.Zero) return context;
        // The Mac thickens a glyph by how light its ink is, and the two drawings are compared pixel by pixel.
        CGContextSetShouldSmoothFonts(context, false);
        CGContextSetRGBFillColor(context, shade, shade, shade, 1);
        CGContextScaleCTM(context, scale, scale);
        foreach (var run in runs) DrawRun(run, context, x, baseline);
        return context;
    }
}
