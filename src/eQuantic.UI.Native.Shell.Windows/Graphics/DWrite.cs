using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Graphics;

/// <summary>
/// DirectWrite through its vtables — the slots in declaration order from <c>dwrite.h</c>, IUnknown
/// first. Only what the text service calls is here; a slot is added when a caller appears, never
/// ahead of one.
/// </summary>
internal static unsafe partial class DWrite
{
    [LibraryImport("dwrite.dll")]
    private static partial int DWriteCreateFactory(uint factoryType, Guid* iid, void** factory);

    private static readonly Guid IID_IDWriteFactory = new("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");
    private static readonly Guid IID_IDWriteFactory5 = new("958db99a-be2a-4f09-af7d-65189803d1d3");
    private static readonly Guid IID_IDWriteTextFormat3 = new("6d3b5641-e550-430d-a85b-b7bf48a93427");
    private static readonly Guid IID_IDWriteTextLayout1 = new("9064d822-80a7-465c-a986-df65f78b8feb");

    /// <summary>DWRITE_TEXT_RANGE: the first code unit and how many, passed by value.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct TextRange(uint start, uint length)
    {
        public readonly uint Start = start;
        public readonly uint Length = length;
    }

    /// <summary>DWRITE_FONT_FEATURE: a font feature's tag and its value, 0 for off, passed by value.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct FontFeature(uint tag, uint parameter)
    {
        public readonly uint Tag = tag;
        public readonly uint Parameter = parameter;
    }

    /// <summary>DWRITE_FONT_FEATURE_TAG_STANDARD_LIGATURES (<c>liga</c>), _CONTEXTUAL_LIGATURES (<c>clig</c>), _KERNING
    /// (<c>kern</c>) and _CONTEXTUAL_ALTERNATES (<c>calt</c>), as DWRITE_MAKE_OPENTYPE_TAG lays a tag out: the first
    /// letter in the lowest byte.</summary>
    public const uint StandardLigatures = 'l' | 'i' << 8 | 'g' << 16 | 'a' << 24;
    public const uint ContextualLigatures = 'c' | 'l' << 8 | 'i' << 16 | 'g' << 24;
    public const uint Kerning = 'k' | 'e' << 8 | 'r' << 16 | 'n' << 24;
    public const uint ContextualAlternates = 'c' | 'a' << 8 | 'l' << 16 | 't' << 24;

    /// <summary>DWRITE_FONT_AXIS_TAG_WEIGHT, <c>wght</c> as DWRITE_MAKE_FONT_AXIS_TAG lays it out: the first
    /// character in the lowest byte.</summary>
    public const uint AxisTagWeight = 'w' | ('g' << 8) | ('h' << 16) | ((uint)'t' << 24);

    /// <summary>DWRITE_FONT_AXIS_VALUE: an axis and the value it is set at.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FontAxisValue
    {
        public uint AxisTag;
        public float Value;
    }

    public const uint StyleNormal = 0;
    public const uint StyleItalic = 2;
    public const uint StretchNormal = 5;
    public const uint WordWrappingWrap = 0;
    /// <summary>DWRITE_WORD_WRAPPING_NO_WRAP: the whole text on one line, past the box if it must —
    /// which is what a line has to do before trimming can cut it.</summary>
    public const uint WordWrappingNoWrap = 1;
    /// <summary>DWRITE_TRIMMING_GRANULARITY_CHARACTER: the cut falls between two clusters, so the
    /// line runs to the character, as a trailing ellipsis does on every other target.</summary>
    public const uint TrimmingGranularityCharacter = 1;
    public const uint LineSpacingUniform = 1;
    public const uint PixelGeometryFlat = 0;
    /// <summary>DWRITE_RENDERING_MODE_NATURAL_SYMMETRIC — unhinted, symmetric anti-aliasing in both
    /// axes: the closest DirectWrite comes to the coverage CoreText produces, so a glyph measures
    /// and looks the same as the Mac's within a pixel.</summary>
    public const uint RenderingModeNaturalSymmetric = 5;

    [StructLayout(LayoutKind.Sequential)]
    public struct FontMetrics
    {
        public ushort DesignUnitsPerEm;
        public ushort Ascent;
        public ushort Descent;
        public short LineGap;
        public ushort CapHeight;
        public ushort XHeight;
        public short UnderlinePosition;
        public ushort UnderlineThickness;
        public short StrikethroughPosition;
        public ushort StrikethroughThickness;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct TextMetrics
    {
        public float Left;
        public float Top;
        public float Width;
        public float WidthIncludingTrailingWhitespace;
        public float Height;
        public float LayoutWidth;
        public float LayoutHeight;
        public uint MaxBidiReorderingDepth;
        public uint LineCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct LineMetrics
    {
        public uint Length;
        public uint TrailingWhitespaceLength;
        public uint NewlineLength;
        public float Height;
        public float Baseline;
        public int IsTrimmed;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ClusterMetrics
    {
        public float Width;
        public ushort Length;
        /// <summary>Bit 0 canWrapLineAfter, bit 1 isWhitespace, bit 2 isNewline, bit 3 isSoftHyphen,
        /// bit 4 isRightToLeft — a C bitfield, read by mask.</summary>
        public ushort Flags;

        public bool IsWhitespace => (Flags & 0x2) != 0;
        public bool IsNewline => (Flags & 0x4) != 0;
    }

    /// <summary>DWRITE_TRIMMING. The delimiter is a WCHAR, held as the two bytes it is, so the
    /// struct is blittable and its count lands at offset 8 as the header's does.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Trimming
    {
        public uint Granularity;
        public ushort Delimiter;
        public uint DelimiterCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct OverhangMetrics
    {
        public float Left;
        public float Top;
        public float Right;
        public float Bottom;
    }

    public static void* CreateFactory()
    {
        void* factory;
        var iid = IID_IDWriteFactory;
        Com.Check(DWriteCreateFactory(0 /* SHARED */, &iid, &factory), "DirectWrite factory creation");
        return factory;
    }

    // ---- IDWriteFactory -----------------------------------------------------------------------

    public static int GetSystemFontCollection(void* factory, void** collection) =>
        ((delegate* unmanaged<void*, void**, int, int>)Com.Method(factory, 3))(factory, collection, 0);

    public static int CreateCustomRenderingParams(void* factory, float gamma, float enhancedContrast,
        float clearTypeLevel, uint pixelGeometry, uint renderingMode, void** renderingParams) =>
        ((delegate* unmanaged<void*, float, float, float, uint, uint, void**, int>)Com.Method(factory, 12))(
            factory, gamma, enhancedContrast, clearTypeLevel, pixelGeometry, renderingMode, renderingParams);

    public static int CreateTextFormat(void* factory, char* familyName, void* collection, int weight,
        uint style, uint stretch, float size, char* locale, void** format) =>
        ((delegate* unmanaged<void*, char*, void*, int, uint, uint, float, char*, void**, int>)Com.Method(factory, 15))(
            factory, familyName, collection, weight, style, stretch, size, locale, format);

    /// <summary>An empty IDWriteTypography, the font features a range of a layout is shaped with. Slot 16.</summary>
    public static int CreateTypography(void* factory, void** typography) =>
        ((delegate* unmanaged<void*, void**, int>)Com.Method(factory, 16))(factory, typography);

    public static int CreateTextLayout(void* factory, char* text, uint length, void* format,
        float maxWidth, float maxHeight, void** layout) =>
        ((delegate* unmanaged<void*, char*, uint, void*, float, float, void**, int>)Com.Method(factory, 18))(
            factory, text, length, format, maxWidth, maxHeight, layout);

    /// <summary>The ellipsis DirectWrite draws where trimming cuts a line, an inline object in the
    /// format's own face and size: the mark is set in the text it stands for. Slot 20, after
    /// CreateGdiCompatibleTextLayout.</summary>
    public static int CreateEllipsisTrimmingSign(void* factory, void* format, void** sign) =>
        ((delegate* unmanaged<void*, void*, void**, int>)Com.Method(factory, 20))(factory, format, sign);

    /// <summary>The factory as an IDWriteFactory5, or null where the system has none (Windows 10
    /// before 1703): in-memory font files and font sets, which a face the app ships needs, begin there.
    /// IUnknown's QueryInterface, slot 0; the caller releases what it answers.</summary>
    public static void* QueryFactory5(void* factory)
    {
        void* factory5;
        var iid = IID_IDWriteFactory5;
        return ((delegate* unmanaged<void*, Guid*, void**, int>)Com.Method(factory, 0))(factory, &iid, &factory5) < 0
            ? null
            : factory5;
    }

    public static int RegisterFontFileLoader(void* factory, void* loader) =>
        ((delegate* unmanaged<void*, void*, int>)Com.Method(factory, 13))(factory, loader);

    public static int UnregisterFontFileLoader(void* factory, void* loader) =>
        ((delegate* unmanaged<void*, void*, int>)Com.Method(factory, 14))(factory, loader);

    // ---- IDWriteFactory3 (through an IDWriteFactory5, which derives from it) ------------------
    //
    // IDWriteFactory1 adds 2 slots after IDWriteFactory's 21 (24–25), IDWriteFactory2 adds 5 (26–30)
    // and IDWriteFactory3 adds 9 (31–39), so its seventh, CreateFontCollectionFromFontSet, is 37.
    // Its two CreateFontFaceReference overloads sit at 33–34, in whichever order the compiler lays
    // overloads out; nothing here calls them, and no slot used here sits between them.

    public static int CreateFontCollectionFromFontSet(void* factory3, void* fontSet, void** collection) =>
        ((delegate* unmanaged<void*, void*, void**, int>)Com.Method(factory3, 37))(factory3, fontSet, collection);

    // ---- IDWriteFactory5 ----------------------------------------------------------------------
    //
    // IDWriteFactory4 adds 3 slots (40–42), so IDWriteFactory5's own begin at 43.

    /// <summary>An IDWriteFontSetBuilder1, which can add a font FILE rather than a face reference.</summary>
    public static int CreateFontSetBuilder1(void* factory5, void** builder) =>
        ((delegate* unmanaged<void*, void**, int>)Com.Method(factory5, 43))(factory5, builder);

    public static int CreateInMemoryFontFileLoader(void* factory5, void** loader) =>
        ((delegate* unmanaged<void*, void**, int>)Com.Method(factory5, 44))(factory5, loader);

    // ---- IDWriteInMemoryFontFileLoader : IDWriteFontFileLoader (CreateStreamFromKey, 3) --------

    /// <summary>A font file over <paramref name="size"/> bytes at <paramref name="data"/>. With no
    /// owner the loader copies them, so the caller's array may go.</summary>
    public static int CreateInMemoryFontFileReference(void* loader, void* factory, void* data, uint size, void* owner,
        void** fontFile) =>
        ((delegate* unmanaged<void*, void*, void*, uint, void*, void**, int>)Com.Method(loader, 4))(
            loader, factory, data, size, owner, fontFile);

    // ---- IDWriteFontSetBuilder (AddFontFaceReference ×2 at 3–4, AddFontSet 5) and its 1 ---------

    public static int CreateFontSet(void* builder, void** fontSet) =>
        ((delegate* unmanaged<void*, void**, int>)Com.Method(builder, 6))(builder, fontSet);

    public static int AddFontFile(void* builder1, void* fontFile) =>
        ((delegate* unmanaged<void*, void*, int>)Com.Method(builder1, 7))(builder1, fontFile);

    // ---- IDWriteFontCollection ----------------------------------------------------------------

    public static int GetFontFamily(void* collection, uint index, void** family) =>
        ((delegate* unmanaged<void*, uint, void**, int>)Com.Method(collection, 4))(collection, index, family);

    public static int FindFamilyName(void* collection, char* familyName, uint* index, int* exists) =>
        ((delegate* unmanaged<void*, char*, uint*, int*, int>)Com.Method(collection, 5))(collection, familyName, index, exists);

    // ---- IDWriteFontList (GetFontCollection 3), which a family derives from -------------------

    public static uint GetFontCount(void* fontList) =>
        ((delegate* unmanaged<void*, uint>)Com.Method(fontList, 4))(fontList);

    public static int GetFont(void* fontList, uint index, void** font) =>
        ((delegate* unmanaged<void*, uint, void**, int>)Com.Method(fontList, 5))(fontList, index, font);

    // ---- IDWriteFontFamily --------------------------------------------------------------------

    public static int GetFamilyNames(void* family, void** names) =>
        ((delegate* unmanaged<void*, void**, int>)Com.Method(family, 6))(family, names);

    public static int GetFirstMatchingFont(void* family, int weight, uint stretch, uint style, void** font) =>
        ((delegate* unmanaged<void*, int, uint, uint, void**, int>)Com.Method(family, 7))(family, weight, stretch, style, font);

    // ---- IDWriteFont (GetFontFamily 3) --------------------------------------------------------

    /// <summary>The weight DirectWrite reads in the face's own file.</summary>
    public static int GetWeight(void* font) =>
        ((delegate* unmanaged<void*, int>)Com.Method(font, 4))(font);

    /// <summary>DWRITE_FONT_SIMULATIONS: what DirectWrite lays over the face, the bold it adds and the
    /// oblique, or <see cref="SimulationsNone"/> for the face as its file draws it.</summary>
    public static uint GetSimulations(void* font) =>
        ((delegate* unmanaged<void*, uint>)Com.Method(font, 10))(font);

    public const uint SimulationsNone = 0;

    public static void GetMetrics(void* font, FontMetrics* metrics) =>
        ((delegate* unmanaged<void*, FontMetrics*, void>)Com.Method(font, 11))(font, metrics);

    // ---- IDWriteLocalizedStrings (GetCount 3, FindLocaleName 4, its locale names 5–6) ---------

    /// <summary>The length of the string at <paramref name="index"/>, in code units, without its terminator.</summary>
    public static int GetStringLength(void* strings, uint index, uint* length) =>
        ((delegate* unmanaged<void*, uint, uint*, int>)Com.Method(strings, 7))(strings, index, length);

    /// <summary>The string at <paramref name="index"/> into a buffer of <paramref name="size"/> code units,
    /// which holds its terminator too.</summary>
    public static int GetString(void* strings, uint index, char* buffer, uint size) =>
        ((delegate* unmanaged<void*, uint, char*, uint, int>)Com.Method(strings, 8))(strings, index, buffer, size);

    // ---- IDWriteTextFormat --------------------------------------------------------------------

    /// <summary>DWRITE_TEXT_ALIGNMENT: 0 leading, 1 trailing, 2 center, 3 justified. Index 3
    /// because it is the FIRST method after IUnknown — and it takes a layout too, which derives
    /// from the format and so repeats its whole table before adding its own at 28.</summary>
    public static int SetTextAlignment(void* format, uint alignment) =>
        ((delegate* unmanaged<void*, uint, int>)Com.Method(format, 3))(format, alignment);

    public const uint TextAlignmentLeading = 0;
    public const uint TextAlignmentTrailing = 1;
    public const uint TextAlignmentCenter = 2;

    public static int SetWordWrapping(void* format, uint wrapping) =>
        ((delegate* unmanaged<void*, uint, int>)Com.Method(format, 5))(format, wrapping);

    /// <summary>Slot 9, after SetIncrementalTabStop. A layout takes it too, as it takes every setter
    /// of the format it derives from.</summary>
    public static int SetTrimming(void* format, Trimming* trimming, void* sign) =>
        ((delegate* unmanaged<void*, Trimming*, void*, int>)Com.Method(format, 9))(format, trimming, sign);

    public static int SetLineSpacing(void* format, uint method, float lineSpacing, float baseline) =>
        ((delegate* unmanaged<void*, uint, float, float, int>)Com.Method(format, 10))(format, method, lineSpacing, baseline);

    // ---- IDWriteTextFormat3 -------------------------------------------------------------------
    //
    // IDWriteTextFormat's own run to 27; IDWriteTextFormat1 adds 8 (28–35), IDWriteTextFormat2 adds 2
    // (36–37), and IDWriteTextFormat3's first, SetFontAxisValues, is 38.

    /// <summary>The format as an IDWriteTextFormat3, or null where the system has none (Windows 10 before
    /// 1809). IUnknown's QueryInterface; the caller releases what it answers.</summary>
    public static void* QueryTextFormat3(void* format)
    {
        void* format3;
        var iid = IID_IDWriteTextFormat3;
        return ((delegate* unmanaged<void*, Guid*, void**, int>)Com.Method(format, 0))(format, &iid, &format3) < 0
            ? null
            : format3;
    }

    public static int SetFontAxisValues(void* format3, FontAxisValue* values, uint count) =>
        ((delegate* unmanaged<void*, FontAxisValue*, uint, int>)Com.Method(format3, 38))(format3, values, count);

    // ---- IDWriteTextLayout --------------------------------------------------------------------

    public static int SetMaxWidth(void* layout, float maxWidth) =>
        ((delegate* unmanaged<void*, float, int>)Com.Method(layout, 28))(layout, maxWidth);

    public static int SetMaxHeight(void* layout, float maxHeight) =>
        ((delegate* unmanaged<void*, float, int>)Com.Method(layout, 29))(layout, maxHeight);

    public static int SetTypography(void* layout, void* typography, TextRange range) =>
        ((delegate* unmanaged<void*, void*, TextRange, int>)Com.Method(layout, 40))(layout, typography, range);

    public static float GetMaxWidth(void* layout) =>
        ((delegate* unmanaged<void*, float>)Com.Method(layout, 42))(layout);

    public static int GetLineMetrics(void* layout, LineMetrics* lines, uint maxLineCount, uint* actualLineCount) =>
        ((delegate* unmanaged<void*, LineMetrics*, uint, uint*, int>)Com.Method(layout, 59))(layout, lines, maxLineCount, actualLineCount);

    public static int GetMetrics(void* layout, TextMetrics* metrics) =>
        ((delegate* unmanaged<void*, TextMetrics*, int>)Com.Method(layout, 60))(layout, metrics);

    public static int GetOverhangMetrics(void* layout, OverhangMetrics* overhangs) =>
        ((delegate* unmanaged<void*, OverhangMetrics*, int>)Com.Method(layout, 61))(layout, overhangs);

    public static int GetClusterMetrics(void* layout, ClusterMetrics* clusters, uint maxClusterCount, uint* actualClusterCount) =>
        ((delegate* unmanaged<void*, ClusterMetrics*, uint, uint*, int>)Com.Method(layout, 62))(layout, clusters, maxClusterCount, actualClusterCount);

    // ---- IDWriteTypography (its first method is AddFontFeature) --------------------------------

    public static int AddFontFeature(void* typography, FontFeature feature) =>
        ((delegate* unmanaged<void*, FontFeature, int>)Com.Method(typography, 3))(typography, feature);

    // ---- IDWriteTextLayout1 -------------------------------------------------------------------
    //
    // IDWriteTextLayout's own run to 66 (HitTestTextRange); IDWriteTextLayout1 adds SetPairKerning (67),
    // GetPairKerning (68) and SetCharacterSpacing (69).

    /// <summary>The layout as an IDWriteTextLayout1 (Windows 8 and later), or null where the system has none. IUnknown's
    /// QueryInterface; the caller releases what it answers.</summary>
    public static void* QueryTextLayout1(void* layout)
    {
        void* layout1;
        var iid = IID_IDWriteTextLayout1;
        return ((delegate* unmanaged<void*, Guid*, void**, int>)Com.Method(layout, 0))(layout, &iid, &layout1) < 0
            ? null
            : layout1;
    }

    /// <summary>The space before and after every character of <paramref name="range"/>, and the least advance a
    /// character keeps, in dp (#2584).</summary>
    public static int SetCharacterSpacing(void* layout1, float leading, float trailing, float minimumAdvance, TextRange range) =>
        ((delegate* unmanaged<void*, float, float, float, TextRange, int>)Com.Method(layout1, 69))(layout1, leading, trailing, minimumAdvance, range);
}
