using System.Linq;

using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// Graphics — the words that draw rather than place. Each lowers to an element the browser paints
/// from data the server already holds: an <c>&lt;svg&gt;</c> of paths, an <c>&lt;img&gt;</c>, a
/// canvas the client takes over. <c>LowerGlyph</c> is shared between two of them, because a vector
/// IS an icon free of the square box.
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>The class of everything drawn that is no text: an icon, a drawing, a canvas that listens to nothing, a
    /// picture, a spinner, a camera's preview. The theme's stylesheet gives it the pointer (TS twin: <c>INK</c>).</summary>
    internal const string Ink = "eq-ink";

    /// <summary>The class of a picture or a frame that fills the width it stands in: a canvas, a drawing, an image, a document.
    /// Where what holds it is as wide as its content, a browser gives it 300 pixels of its own, or an image its file's width,
    /// and in a sideways view's room it asks for none (TS twin: <c>FILLS_WIDTH</c>).</summary>
    internal const string FillsWidth = "eq-fill-w";

    /// <summary>
    /// Spec B15, drawn inside the fence: an SVG of 8 rrect bars (2×5 in the 16 viewBox) rotated
    /// i·45° about the center; the phase stagger rides per-bar NEGATIVE animation-delays over the
    /// generated 800ms 1→0.3 fade (exact parity with the native f(t) alphas). Color inherits via
    /// currentColor exactly like Icon; the 400ms anti-flash appear delay and the Reduce Motion
    /// pulse-in-place (delays zeroed) live in the generated stylesheet.
    /// </summary>
    private HtmlElement LowerSpinner(Spinner spinner)
    {
        var svg = new RealizedElement("svg")
        {
            ClassName = $"{Ink} eq-spinner",
            Style = new HtmlStyle
            {
                Width = TokenCss.Px(spinner.Size),
                Height = TokenCss.Px(spinner.Size),
                Color = spinner.Color is { } tint ? TokenCss.Value(tint) : null,
            },
            RawAttributes = new Dictionary<string, string>
            {
                ["viewBox"] = "0 0 16 16",
                ["fill"] = "currentColor",
                ["aria-hidden"] = "true",
            },
        };

        var step = Spinner.RevolutionMs / 8;
        for (var i = 0; i < 8; i++)
        {
            var bar = new RealizedElement("rect")
            {
                Style = new HtmlStyle { AnimationDelay = $"-{i * step}ms" },
                RawAttributes = new Dictionary<string, string>
                {
                    ["x"] = "7",
                    ["y"] = "0",
                    ["width"] = "2",
                    ["height"] = "5",
                    ["rx"] = "1",
                    ["transform"] = $"rotate({i * 45} 8 8)",
                },
            };
            svg.Children.Add(bar);
        }
        return svg;
    }

    /// <summary>
    /// W3 lowering: the app's own drawing as one inline <c>&lt;svg&gt;</c> whose children are the
    /// shapes it painted, in call order.
    /// <para>
    /// SVG rather than <c>&lt;canvas&gt;</c> for the reasons the rest of this realizer chose it: it
    /// SSRs to the same pixels it hydrates to, it scales with the device pixel ratio for free, and
    /// the reconciler diffs it like any other markup. A <c>&lt;canvas&gt;</c> would be a blank
    /// rectangle on the server and a second rendering model to keep in step.
    /// </para>
    /// <para>
    /// The pointer handlers are MARKED here (<c>data-eq-canvas</c>) and wired by the runtime, which
    /// is the same contract Shortcut uses: SSR has no pointer events, so the marker is the whole
    /// server-side story and the hydrated DOM is identical.
    /// </para>
    /// </summary>
    private HtmlElement LowerCanvas(Canvas canvas)
    {
        var width = canvas.Width.Kind == SizeKind.Fixed ? canvas.Width.Value : 0;
        var height = canvas.Height.Kind == SizeKind.Fixed ? canvas.Height.Value : 0;
        var measured = width > 0 && height > 0;

        // A FIXED canvas knows its box here, so SSR carries the finished picture. A FILLING one
        // does not — CSS decides its box after this markup exists — so the server emits the shell
        // and the runtime draws it once the element has been measured (canvas-surface.ts), then
        // again on every resize. Photon needs none of this: it lays out and paints every frame, so
        // the painter there always answers with the real box. Drawing here at zero instead would
        // put every `Width / 2` in the top-left corner and leave it there.
        var painter = new SvgCanvasPainter(width, height);
        if (measured) canvas.Draw(painter);

        var svg = new RealizedElement("svg")
        {
            Style = new HtmlStyle
            {
                // Block for the same reason every other inline svg here is: an inline one would
                // sit on the text baseline of whatever box holds it.
                Display = Display.Block,
                Width = canvas.Width.Kind == SizeKind.Fixed ? TokenCss.Px(width) : "100%",
                Height = canvas.Height.Kind == SizeKind.Fixed ? TokenCss.Px(height) : "100%",
            },
            RawAttributes = new Dictionary<string, string>(),
        };
        // A viewBox only when the box is known: with a filling canvas the app draws in the SAME
        // coordinates the browser lays out, so no scaling should happen at all.
        if (measured)
            svg.RawAttributes["viewBox"] = $"0 0 {TokenCss.Number(width)} {TokenCss.Number(height)}";

        if (canvas.Label is { Length: > 0 } label)
        {
            svg.RawAttributes["role"] = "img";
            svg.RawAttributes["aria-label"] = label;
        }
        else svg.RawAttributes["aria-hidden"] = "true";

        var interactive = canvas.OnPointerDown is not null || canvas.OnPointerMove is not null
            || canvas.OnPointerUp is not null || canvas.OnPointerLeave is not null || canvas.OnPointerCancel is not null;
        // NO marker from the server, and that is deliberate rather than an omission. The runtime's
        // surface controller looks a declaration up BY PATH, and the path is a client-side identity
        // this realizer does not have — emitting a placeholder instead would be worse than emitting
        // nothing, because the reconciler adds a missing data attribute but does not overwrite one
        // that is already there, so the placeholder would stick and the canvas would never paint.
        // The client marks it on hydration, exactly as InView does for the same reason.

        if (canvas.Width.Kind != SizeKind.Fixed) svg.ClassName = FillsWidth;
        if (interactive)
        {
            // DataAttributes is nullable and starts null — indexing it would have thrown on the
            // first interactive canvas anyone wrote.
            svg.DataAttributes ??= new Dictionary<string, string>();
            svg.DataAttributes["eq-canvas"] = "1";
            // And it TAKES the pointer, explicitly: `pointer-events` inherits, and the layers of a
            // Stack switch it off so the picture on top never blocks the control beneath — which
            // silenced a chart's own canvas inside its plot Stack: the hover fell through to the
            // card behind it and the tooltip never came. On Photon the canvas registers its own
            // region; this is the same statement in the DOM's language (see lowering/canvas.ts).
            svg.Style.PointerEvents = "auto";
            // And a finger's drag is the canvas's, not the page's, when its handlers FOLLOW a drag: a
            // press and a move (#1786). With the browser's default `touch-action` a phone scrolled the
            // sheet under the frame editor's drag and cancelled the pointer stream it was following. A
            // canvas that only hovers (a chart's tooltip) or only takes a press leaves the finger to the
            // page, or a full-width chart would trap the scroll. Flutter's rule: a GestureDetector with
            // a pan wins the arena, a MouseRegion and a tap do not. Photon routes the touch to the
            // canvas's region already. The twin writes the same declaration (lowering/canvas.ts).
            if (canvas.OnPointerDown is not null && canvas.OnPointerMove is not null)
                svg.Style.TouchAction = "none";
        }
        else
        {
            // One that listens to nothing is a picture: what stands behind it is not under the pointer
            // there, as behind an icon or an image (#2871). In a control it is the control's.
            svg.ClassName = svg.ClassName is null ? Ink : $"{Ink} {FillsWidth}";
        }

        foreach (var shape in painter.Shapes) svg.Children.Add(shape);
        return svg;
    }

    /// <summary>A vector shape lowers exactly like an icon — the differences are that its size is
    /// the author's alone, and that its box need not be square.</summary>
    private HtmlElement LowerVector(Vector vector) =>
        LowerGlyph(vector.Glyph, vector.Size, vector.Height, vector.Color, vector.Label);

    /// <summary>
    /// Spec A10 lowering: inline 24×24-viewBox SVG with the registry's single alpha-mask path and
    /// <c>fill="currentColor"</c> — the tint rides the CSS <c>color</c> property exactly like text
    /// (token → light-dark()). Null color inherits; null label = decorative (aria-hidden). An icon
    /// that names no size takes the one the boxes above it state (#1577).
    /// </summary>
    private HtmlElement LowerIcon(Icon icon)
    {
        var side = icon.SizeUnder(_content);
        return LowerGlyph(icon.Glyph, side, side, icon.Color, icon.Label);
    }

    /// <summary>
    /// Artwork stays VECTOR in the DOM: one inline <c>&lt;svg&gt;</c> carrying the drawing's own
    /// viewBox, and one <c>&lt;path&gt;</c> per shape with the paint the file chose. It scales
    /// without blurring, it prints, and it costs no request.
    /// <para>
    /// The shapes the file left as <c>currentColor</c> are emitted as <c>currentColor</c> — the
    /// word, not a resolved value — so the CSS colour on the wrapper answers them. That is what
    /// makes a monochrome mark follow the theme, and it is why the tint is set as `color` rather
    /// than painted into every path.
    /// </para>
    /// </summary>
    private HtmlElement LowerDrawing(Drawing drawing)
    {
        var svg = new RealizedElement("svg")
        {
            ClassName = drawing.Width.Kind == SizeKind.Fill ? $"{Ink} {FillsWidth}" : Ink,
            Style = new HtmlStyle
            {
                // Block for the same reason a glyph is: an inline svg sits on the text baseline of
                // whatever holds it and picks up a line box it never asked for.
                Display = Display.Block,
                // A dp width is the box, both axes in px as ever. A fill width is the parent's:
                // `100%`, and the artwork's own aspect decides the height unless the author did,
                // the same derivation the dp form makes, left to the browser because only it knows
                // the width it is deriving from.
                Width = drawing.Width.Kind == SizeKind.Fixed ? TokenCss.Px(drawing.Width.Value) : Size(drawing.Width, vertical: false),
                Height = drawing.Width.Kind == SizeKind.Fixed
                    ? TokenCss.Px(drawing.HeightAt(drawing.Width.Value))
                    : drawing.Height > 0 ? TokenCss.Px(drawing.Height) : null,
                AspectRatio = drawing.Width.Kind != SizeKind.Fixed && drawing.Height <= 0
                    ? TokenCss.Number(drawing.Aspect)
                    : null,
                Color = drawing.Tint is { } tint ? TokenCss.Value(tint) : null,
            },
        };
        svg.RawAttributes = new Dictionary<string, string>
        {
            ["viewBox"] = drawing.Artwork.ViewBox,
            // Each axis scales independently, matching the box the author asked for — the same
            // contract Vector states. A caller who wants the artwork undistorted omits the height
            // and gets the drawing's own aspect.
            ["preserveAspectRatio"] = "none",
            ["fill"] = "none",
        };
        // A drawing whose shapes are inputs is a GROUP of controls, never hidden: aria-hidden would take
        // every concelho out of the reader's reach with the picture (#674).
        var hasInputs = drawing.Artwork.Shapes.Any(shape => shape.IsInput);
        if (hasInputs) svg.RawAttributes["role"] = "group";
        if (drawing.Label is { Length: > 0 } label) svg.RawAttributes["aria-label"] = label;
        else if (!hasInputs) svg.RawAttributes["aria-hidden"] = "true";

        // Every run the artwork paints with, declared once and referenced by the shapes. The id is
        // the hash of the gradient ITSELF unless another run holds it, so two shapes sharing a run
        // share a def and two runs never share an id (#1947): the sink that holds the definitions
        // owns the ids, and the shape names the one it answers.
        //
        // WHERE that def goes is the document's business, not this drawing's. Inline, a second
        // drawing with the same run declares the same id again, and `url(#id)` binds to the first in
        // DOCUMENT order — which, once an AdaptiveNode puts every arm in the page, is the arm the
        // media query hides. A paint server in a display:none subtree is not rendered, so the shape
        // came out unpainted on the layout it was meant for. With a sink armed the runs go to the
        // page's one container instead; without one — a drawing realized alone, a unit test — they
        // stay inline, in a sink of the drawing's own, because there is no document to put a container in.
        var sink = _channels?.Gradients;
        var gradients = sink ?? new GradientSink();
        var shapes = drawing.Artwork.Shapes;
        var paths = DrawingElements.Shapes(drawing.Artwork, gradients);
        if (sink is null && !gradients.IsEmpty) svg.Children.Add(gradients.Defs());

        for (var i = 0; i < paths.Count; i++)
        {
            if (shapes[i].IsInput) MakeInput(paths[i], shapes[i]);
            svg.Children.Add(paths[i]);
        }
        return svg;
    }

    /// <summary>
    /// An input shape (#674): a button the browser tests by its path, a Tab stop that Enter and Space
    /// press (the runtime's <c>press-keys.ts</c>, which turns them into its click), named by its label and stating its toggle state as pressed-ness, as a
    /// <see cref="Pressable"/> does. The pointer is taken inside the path whatever it is painted with
    /// (<c>visibleFill</c>), which is Photon's <c>Path.contains</c>; <c>eq-shape</c> is the class the
    /// theme's focus ring strokes the outline by; the hover is the shape's own diff under
    /// <c>:hover</c>, through the members a path has.
    /// </summary>
    private static void MakeInput(RealizedElement path, VectorShape shape)
    {
        path.ClassName = "eq-shape";
        path.Style = new HtmlStyle { Cursor = "pointer", PointerEvents = "visibleFill" };
        path.Role = "button";
        path.TabIndex = 0;
        path.AriaLabel = Name(shape.Label);
        if (shape.Selected is { } selected) path.AriaPressed = selected ? "true" : "false";
        path.OnClick = shape.OnPressed;
        if (shape.Hover is { } hover)
            foreach (var (property, value) in ShapeHoverDeclarations(hover))
                path.PseudoDeclarations.Add((":hover", property, value));
    }

    /// <summary>A shape's hover as declarations, in this order on both producers: its fill, its stroke's
    /// colour and width, and its opacity — the members of a <see cref="StyleDiff"/> a path has.</summary>
    private static IEnumerable<(string Property, string Value)> ShapeHoverDeclarations(StyleDiff hover)
    {
        if (hover.Background is SolidBrush fill) yield return ("fill", TokenCss.Value(fill.Color));
        // A shape's stroke is one line, so its border is one side for all (VectorShape.Hover refuses any other).
        if (hover.Border is { Start: var side })
        {
            yield return ("stroke", TokenCss.Value(side.Color));
            yield return ("stroke-width", TokenCss.Number(side.Width));
        }
        if (hover.Opacity is { } opacity) yield return ("opacity", TokenCss.Number(opacity));
    }


    private HtmlElement LowerGlyph(IconGlyph glyph, float width, float height, ColorToken? color, string? label)
    {
        var svg = new RealizedElement("svg")
        {
            ClassName = Ink,
            Style = new HtmlStyle
            {
                // Block, not inline: an inline svg sits on the TEXT BASELINE of whatever box
                // holds it, and inherits a line box — a 9dp arrowhead inside a positioned
                // wrapper rendered ~a descender below the line it was aimed at. Flex items
                // ignore display, so every icon in a Row is unaffected.
                Display = Display.Block,
                Width = TokenCss.Px(width),
                Height = TokenCss.Px(height),
                Color = color is { } tint ? TokenCss.Value(tint) : null,
                // A glyph that points along the reading turns where its element reads right to left.
                // The sign is --eq-inline, inherited from the nearest [dir], so it also stays put
                // inside a dir="ltr" surface and follows a culture switch with no new build. The
                // individual `scale` property, which composes with any `transform` the glyph's
                // author or parent writes (the reason a draggable's offset rides `translate`, #511).
                Scale = glyph.MatchTextDirection ? "var(--eq-inline, 1) 1" : null,
            },
        };
        svg.RawAttributes = new Dictionary<string, string>
        {
            ["viewBox"] = glyph.ViewBox,
        };
        // Fill glyphs are alpha masks; stroke glyphs are the outline family (2dp round — spec §07).
        if (glyph.Style == IconGlyphStyle.Stroke)
        {
            svg.RawAttributes["fill"] = "none";
            svg.RawAttributes["stroke"] = "currentColor";
            svg.RawAttributes["stroke-width"] = glyph.StrokeWidth.ToString(System.Globalization.CultureInfo.InvariantCulture);
            svg.RawAttributes["stroke-linecap"] = "round";
            svg.RawAttributes["stroke-linejoin"] = "round";
        }
        else
        {
            svg.RawAttributes["fill"] = "currentColor";
        }
        if (label is { Length: > 0 })
        {
            // A10: "with label → image role". An aria-label on a bare <svg> gives the node a NAME
            // and no role, so a screen reader announces the words and cannot say what they belong
            // to — some read it as a group, some as nothing. The native bridges have emitted
            // SemanticRole.Image for a labelled glyph since the a11y pass (Semantics.cs), so this was
            // also the web disagreeing with its own twin.
            svg.RawAttributes["aria-label"] = label;
            svg.RawAttributes["role"] = "img";
        }
        else svg.RawAttributes["aria-hidden"] = "true";

        var glyphPath = new RealizedElement("path");
        glyphPath.RawAttributes = new Dictionary<string, string> { ["d"] = glyph.Path };
        if (glyph.EvenOdd) glyphPath.RawAttributes["fill-rule"] = "evenodd";
        svg.Children.Add(glyphPath);
        return svg;
    }
    /// <summary>
    /// The live surface (TS twin: lowerCameraPreview). No session — which is every SSR, since a
    /// stream only ever exists client-side — renders the SurfaceSubtle placeholder div both
    /// realizers agree on; with one, the muted autoplaying video the runtime wires by session id.
    /// </summary>
    private HtmlElement LowerCameraPreview(CameraPreview camera)
    {
        var style = new HtmlStyle
        {
            Width = TokenCss.Px(camera.Width),
            Height = TokenCss.Px(camera.Height),
            ObjectFit = "cover",
            Background = "var(--eq-color-surface-subtle)",
            BorderRadius = camera.CornerRadius.IsZero ? null : TokenCss.Radius(camera.CornerRadius),
        };
        if (camera.Session is null) return new RealizedElement("div") { ClassName = Ink, Style = style };
        var attributes = new Dictionary<string, string>
        {
            ["data-eq-camera"] = camera.Session.Id,
            ["autoplay"] = "",
            ["muted"] = "",
            ["playsinline"] = "",
        };
        if (Name(camera.Label) is { } name) attributes["aria-label"] = name;
        return new RealizedElement("video") { ClassName = Ink, Style = style, RawAttributes = attributes };
    }

    /// <summary>
    /// What a <see cref="WebSandbox"/> flag loosens of the frame's own isolation: its token in the
    /// iframe's <c>sandbox</c>, in the order the flags are declared.
    /// </summary>
    private static readonly (WebSandbox Flag, string Token)[] SandboxTokens =
    [
        (WebSandbox.Scripts, "allow-scripts"),
        (WebSandbox.SameOrigin, "allow-same-origin"),
        (WebSandbox.Forms, "allow-forms"),
        (WebSandbox.Popups, "allow-popups"),
    ];

    /// <summary>
    /// What a <see cref="WebSandbox"/> flag hands the document of its page's: the features the iframe's
    /// <c>allow</c> delegates to it (Permissions Policy), in the order the flags are declared. A passkey
    /// is two features, signing in and creating one. <c>WebFrameRealizerTests</c> fails on a flag that
    /// is in neither table.
    /// </summary>
    private static readonly (WebSandbox Flag, string Feature)[] DelegatedFeatures =
    [
        (WebSandbox.Payment, "payment"),
        (WebSandbox.Camera, "camera"),
        (WebSandbox.Microphone, "microphone"),
        (WebSandbox.Location, "geolocation"),
        (WebSandbox.Fullscreen, "fullscreen"),
        (WebSandbox.CopyToClipboard, "clipboard-write"),
        (WebSandbox.Passkeys, "publickey-credentials-get"),
        (WebSandbox.Passkeys, "publickey-credentials-create"),
    ];

    /// <summary>
    /// A sandboxed <c>iframe</c>. <c>sandbox</c> is ALWAYS present — an empty value is the locked
    /// frame, and each flag that loosens the isolation appends its <c>allow-</c> token. A flag that
    /// hands the document something of the page's writes its feature into <c>allow</c>, which is
    /// absent when there is none (#1228). The border is the frame's own 1990s default, so it goes.
    /// <para>
    /// The content is ONE attribute and no precedence: <see cref="WebContent"/> can only be an
    /// address or a document, so this reads which and writes it. It used to be an <c>if/else if</c>
    /// over two nullable strings, with the rule that inline won stated here in prose.
    /// </para>
    /// <para>
    /// The browser's half writes the same two attributes from the same flags (<c>lowering/web-frame.ts</c>), and
    /// <c>WebFrameRealizerTests</c> pins both against <c>web-frame-attributes.fixture.json</c>.
    /// </para>
    /// <para>
    /// A frame that talks (<see cref="WebFrame.OnMessage"/> or <see cref="WebFrame.Post"/>) to a
    /// document without an origin of its own is refused, naming the fix (#2078): a document handed over
    /// whole has none, and one framed without <see cref="WebSandbox.SameOrigin"/> is given an opaque one,
    /// so no message could be traced to it or addressed to it and the channel would be silent. The
    /// browser's half refuses the same frames with the same words, pinned against
    /// <c>web-frame-channel.fixture.json</c>. <see cref="WebSandbox.SameOrigin"/> is never added here:
    /// that would loosen the isolation the developer chose.
    /// </para>
    /// </summary>
    private HtmlElement LowerWebFrame(WebFrame frame)
    {
        if (frame.OnMessage is not null || frame.Post is not null)
        {
            if (frame.Content.IsInline)
                throw new InvalidOperationException(
                    $"The WebFrame \"{frame.Title}\" talks (OnMessage or Post) to a document handed over whole, which has no "
                    + "origin of its own a message could be traced to or addressed to, so the channel would hear and send "
                    + "nothing. Load the document by address, with WebContent.Url, or drop OnMessage and Post (#2078).");
            if (!frame.Sandbox.HasFlag(WebSandbox.SameOrigin))
                throw new InvalidOperationException(
                    $"The WebFrame \"{frame.Title}\" talks (OnMessage or Post), and its Sandbox lacks WebSandbox.SameOrigin: "
                    + "the browser gives its document an opaque origin, so no message could be traced to it or addressed to "
                    + "it, and the channel would hear and send nothing. Add WebSandbox.SameOrigin to its Sandbox, or drop "
                    + "OnMessage and Post (#2078).");
        }

        var attributes = new Dictionary<string, string>
        {
            ["sandbox"] = string.Join(' ', SandboxTokens.Where(entry => frame.Sandbox.HasFlag(entry.Flag)).Select(entry => entry.Token)),
            ["title"] = frame.Title,
        };
        if (DelegatedFeatures.Where(entry => frame.Sandbox.HasFlag(entry.Flag)).Select(entry => entry.Feature).ToList()
            is { Count: > 0 } features)
            attributes["allow"] = string.Join("; ", features);
        if (frame.Content.Value is { Length: > 0 } content)
            attributes[frame.Content.IsInline ? "srcdoc" : "src"] = content;

        return new RealizedElement("iframe")
        {
            ClassName = frame.Width.Kind == SizeKind.Fill ? FillsWidth : null,
            Style = new HtmlStyle
            {
                // A document takes the pointer, as a scroller does, so the frame declares itself a
                // target: `none` inherits from any transparent row or column above it, and a frame
                // that is not a target passed every press to the page behind it (#2078).
                PointerEvents = "auto",
                // Every size a box takes, as the browser's twin writes it: a frame as tall as the window
                // less a bar, and a fixed frame that a flex row never squeezes. A size of its own the server
                // left out was drawn by the browser alone, and the page did not hydrate as it was served (#2097).
                Width = Size(frame.Width),
                Height = Size(frame.Height, vertical: true),
                FlexShrink = Rigid(frame.Width, frame.Height),
                Border = "0",
                Display = Display.Block,
                BorderRadius = frame.CornerRadius.IsZero ? null : TokenCss.Radius(frame.CornerRadius),
            },
            RawAttributes = attributes,
        };
    }
    /// <summary>Spec A11 lowering: an <c>&lt;img&gt;</c> whose box is written before its file arrives
    /// (<see cref="ImageBox"/>), with object-fit and the rrect clip via border-radius; empty alt = decorative (HTML
    /// semantics).</summary>
    private HtmlElement LowerImage(Primitives.Image image, bool? horizontalAxis)
    {
        // The focal point and the zoom (#1785) in the browser's own terms: `object-position` holds the
        // picture's point at the same fraction of the box, and a scale around that point zooms it, which
        // keeps the point in place and the box covered. A zoomed picture overflows its element, so a
        // frame of the box's size clips it and carries the radius. The defaults write nothing, so a page
        // that sets neither is the markup it always was. The twin writes the same declarations.
        var held = image.FocalPoint != new Point(0.5f, 0.5f) || image.Zoom != 1;
        var origin = held ? $"{Fraction(image.FocalPoint.X)} {Fraction(image.FocalPoint.Y)}" : null;
        var zoomed = image.Zoom != 1;
        var radius = image.CornerRadius.IsZero ? null : TokenCss.Radius(image.CornerRadius);
        var (box, inPixels) = ImageBox(image, horizontalAxis);
        // Inside a zoom's frame the picture is the box's pixels where both are known, and the frame's whole otherwise.
        var style = !zoomed ? box : new HtmlStyle
        {
            Display = Display.Block,
            Width = inPixels ? box.Width : "100%",
            Height = inPixels ? box.Height : "100%",
        };
        style.ObjectFit = image.Fit switch
        {
            ImageFit.Contain => "contain",
            ImageFit.Stretch => "fill",
            _ => "cover",
        };
        style.ObjectPosition = origin;
        style.Transform = zoomed ? $"scale({TokenCss.Number(image.Zoom)})" : null;
        style.TransformOrigin = zoomed ? origin : null;
        style.BorderRadius = zoomed ? null : radius;
        // In a room that takes its width from what it holds, one that fills would give it the file's own (#2938).
        var ink = image.Width.Kind == SizeKind.Fill ? $"{Ink} {FillsWidth}" : Ink;
        var element = new RealizedElement("img")
        {
            ClassName = ink,
            Style = style,
            RawAttributes = new Dictionary<string, string>
            {
                ["src"] = image.Source.Location,
                ["alt"] = image.Label,
            },
        };
        if (image.DarkSource?.Location is not { Length: > 0 } darkSource) return zoomed ? Framed(box, radius, element) : element;

        // A PAIR of artworks, resolved the way a ColorToken is: both ship, CSS shows one. The
        // generated .eq-themed-* rules follow the OS preference AND the app's own forced mode
        // (the theme controller stamps data-theme), so nothing decides this at paint time.
        element.ClassName = $"{ink} eq-themed-light";
        var dark = new RealizedElement("img")
        {
            ClassName = $"{ink} eq-themed-dark",
            Style = element.Style,
            RawAttributes = new Dictionary<string, string>
            {
                ["src"] = darkSource,
                ["alt"] = image.Label,
            },
        };
        var pair = new RealizedElement("span")
        {
            Style = new HtmlStyle { Display = Display.Contents },
        };
        pair.Children.Add(element);
        pair.Children.Add(dark);
        return zoomed ? Framed(box, radius, pair) : pair;
    }

    /// <summary>A fraction of the box as a CSS percentage, the single product written as every number
    /// is (<see cref="TokenCss.Number"/>), so the twin's <c>num</c> mints the same atomic class.</summary>
    private static string Fraction(float value) => TokenCss.Number(value * 100f) + "%";

    /// <summary>
    /// The declarations an image's box is laid out by before its file is read (#682), the same for the picture and for
    /// the frame of a zoomed one, and whether both sizes are pixels. A size the box does not give is computed from the
    /// other where that one is a number, and otherwise left to <c>fit-content</c> and the ratio, so no line stretches the
    /// axis the aspect decides. The ratio is a bare number, never <c>auto</c>, which would yield to the file's; no
    /// <c>width</c> or <c>height</c> attribute is written, since they map to <c>auto w / h</c>. An image whose sizes say
    /// nothing of its shape, or whose height fills with its width left out, takes no extent from its picture
    /// (<c>contain: size</c>). The twin writes the same.
    /// </summary>
    private (HtmlStyle Box, bool InPixels) ImageBox(Primitives.Image image, bool? horizontalAxis)
    {
        var (width, height) = (image.Width, image.Height);
        var (fitWidth, fitHeight) = (false, false);
        if (width.Kind == SizeKind.Hug && height.Kind == SizeKind.Hug)
            (width, height) = (image.Source.Width, image.HeightAt(image.Source.Width));
        else if (height.Kind == SizeKind.Hug)
        {
            if (width.Kind == SizeKind.Fixed) height = image.HeightAt(width.Value);
            else fitHeight = true;
        }
        else if (width.Kind == SizeKind.Hug)
        {
            if (height.Kind == SizeKind.Fixed) width = image.WidthAt(height.Value);
            else fitWidth = true;
        }

        var inPixels = width.Kind == SizeKind.Fixed && height.Kind == SizeKind.Fixed;
        // A height that fills with the width left out is bounded by nothing where the parent takes its height from its
        // content, and the picture decided it once it arrived: contained, with the source's size standing in for it,
        // which is Photon's rectangle there. Where the height is known, the ratio gives the width either way.
        var filledHeight = fitWidth && height.Kind == SizeKind.Fill;
        return (new HtmlStyle
        {
            // Every image is a block, as a drawing is: an inline one leaves the text line's descent under it.
            Display = Display.Block,
            Width = fitWidth ? "fit-content" : Size(width),
            Height = fitHeight ? "fit-content" : Size(height, vertical: true),
            AspectRatio = !inPixels && image.Aspect > 0 ? TokenCss.Number(image.Aspect) : null,
            Contain = !inPixels && (image.Aspect <= 0 || filledHeight) ? "size" : null,
            ContainIntrinsicSize = filledHeight && image.Source.Width > 0
                ? $"{TokenCss.Px(image.Source.Width)} {TokenCss.Px(image.HeightAt(image.Source.Width))}"
                : null,
            // A filling one may shrink, as every filling box may.
            MinWidth = width.Kind == SizeKind.Fill ? "0" : null,
            MinHeight = height.Kind == SizeKind.Fill ? "0" : null,
            // A size along the line that is stated (a number, or the window less an inset) or that the ratio derives is
            // not squeezed, as Photon holds it: a browser squeezed one before its file arrived and not after. One across
            // the line says nothing of what the line may take, so a filling image beside a stated height gives room back
            // (#682; a box's `Rigid` reads either side, which is #3006). With no line known it is as a box.
            FlexShrink = horizontalAxis switch
            {
                true => Stated(width) || fitWidth ? "0" : null,
                false => Stated(height) || fitHeight ? "0" : null,
                null => Rigid(width, height),
            },
        }, inPixels);
    }

    /// <summary>Whether a side says its own extent: every one but a fill, which takes what its parent offers, and one
    /// left out, which follows from the other.</summary>
    private static bool Stated(SizeValue size) => size.Kind is not (SizeKind.Fill or SizeKind.Hug);

    /// <summary>The box a zoomed picture is clipped by: the image's own box, its radius, and no overflow.</summary>
    private static HtmlElement Framed(HtmlStyle box, string? radius, HtmlElement picture)
    {
        box.Overflow = "hidden";
        box.BorderRadius = radius;
        var frame = new RealizedElement("span") { Style = box };
        frame.Children.Add(picture);
        return frame;
    }
}
