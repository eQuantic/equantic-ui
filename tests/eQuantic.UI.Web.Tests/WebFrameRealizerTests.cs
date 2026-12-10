using System.Runtime.CompilerServices;
using eQuantic.UI.Web;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// WebFrame web lowering: a sandboxed iframe whose <c>sandbox</c> is ALWAYS present (empty =
/// locked), the ONE content attribute its <see cref="WebContent"/> names, fill-by-default sizing,
/// and a title for assistive tech.
/// <para>
/// There used to be a <c>DocumentWins_WhenBothAreSet</c> here, pinning that an inline document
/// beat an address when a caller set both. It is gone because the state it pinned cannot be built
/// any more — <see cref="WebContent"/> is an address or a document and never both — and
/// <see cref="TheTwoFormsAreTheOnlyTwo"/> below asserts that in its place. A precedence nobody can
/// reach is not a behaviour to keep testing; it was a rule the type now enforces.
/// </para>
/// </summary>
public class WebFrameRealizerTests
{
    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, PhotonTheme.Instance).Render();

    [Fact]
    public void InlineDocument_BecomesASandboxedSrcdocIframe()
    {
        var node = Render(new WebFrame(WebContent.Document("<!doctype html><p>hello</p>"), "Live preview")
        {
            Sandbox = WebSandbox.Scripts | WebSandbox.SameOrigin,
        });

        node.Tag.Should().Be("iframe");
        node.Attributes["srcdoc"].Should().Be("<!doctype html><p>hello</p>");
        node.Attributes.Should().NotContainKey("src");
        node.Attributes["sandbox"].Should().Be("allow-scripts allow-same-origin");
        node.Attributes["title"].Should().Be("Live preview");
    }

    [Fact]
    public void ByAddress_UsesSrc_AndFillsTheParentByDefault()
    {
        var node = Render(new WebFrame(WebContent.Url("https://example.com/embed"), "Embed"));

        node.Attributes["src"].Should().Be("https://example.com/embed");
        node.Attributes.Should().NotContainKey("srcdoc");
        var style = node.Attributes["style"]!;
        style.Should().Contain("width: 100%");
        style.Should().Contain("height: 100%");
        style.Should().Contain("border: 0");
    }

    /// <summary>
    /// A frame inside a column is pressed (#2078). The realizer writes <c>pointer-events: none</c> on a
    /// row or a column that paints nothing, so a press passes through it to what is behind, and the
    /// iframe inherited it: every press inside the document went to the page behind the frame, and a
    /// framed page's button could never be pressed. Measured in Chromium on the sample's frames screen.
    /// </summary>
    [Fact]
    public void AFrameInsideAColumn_TakesThePointer()
    {
        var column = Render(new Column { new WebFrame(WebContent.Url("https://example.com/embed"), "Embed") });

        column.Attributes["style"]!.Should().Contain("pointer-events: none", "a column that paints nothing lets a press through");
        var frame = column.Children.Single(child => child.Tag == "iframe");
        frame.Attributes["style"]!.Should().Contain("pointer-events: auto", "the document in the frame is what a press inside it is for");
    }

    [Fact]
    public void LockedFrame_EmitsTheEmptySandbox()
    {
        // Empty sandbox = maximum isolation. The attribute MUST still be there: omitting it is
        // the opposite — no isolation at all.
        Render(new WebFrame(WebContent.Url("/x"), "Locked") { Sandbox = WebSandbox.None })
            .Attributes["sandbox"].Should().Be("");
    }

    [Fact]
    public void ExplicitSize_AndRadius_LowerLikeImage()
    {
        var style = Render(new WebFrame(WebContent.Url("/x"), "Sized")
        {
            Width = 640,
            Height = 360,
            CornerRadius = new CornerRadii(Radius.Md),
        }).Attributes["style"]!;

        style.Should().Contain("width: 640px");
        style.Should().Contain("height: 360px");
        style.Should().Contain("border-radius: 10px");
    }

    /// <summary>
    /// A frame of a fixed size is not squeezed by a flex row, and a frame as tall as the window less a bar is
    /// that tall, as the browser's twin writes them. The server wrote neither, so a page that framed the site it
    /// edits at a phone's width, as tall as the window allowed, did not hydrate as it was served.
    /// </summary>
    [Fact]
    public void AFixedFrame_DoesNotShrink_AndAFrameTheWindowsHeightLessABar_IsThatTall()
    {
        var phone = Render(new WebFrame(WebContent.Url("/x"), "Phone")
        {
            Width = SizeValue.Fixed(390),
            Height = SizeValue.WindowMinus(120),
        }).Attributes["style"]!;
        var filling = Render(new WebFrame(WebContent.Url("/x"), "Filling")).Attributes["style"]!;

        phone.Should().Contain("width: 390px").And.Contain("height: calc(100vh - 120px)").And.Contain("flex-shrink: 0");
        filling.Should().NotContain("flex-shrink", "a frame that fills what it is offered shrinks with it");
    }

    /// <summary>
    /// The exclusion, asserted where it now lives. Each form carries its own string and sets its
    /// own attribute, and NEITHER leaves the other reachable — so the realizer's one line has no
    /// second case to get wrong, and there is no "both" for a caller to build.
    /// </summary>
    [Fact]
    public void TheTwoFormsAreTheOnlyTwo()
    {
        var url = WebContent.Url("https://example.com/a");
        var document = WebContent.Document("<p>a</p>");

        url.IsInline.Should().BeFalse();
        url.Value.Should().Be("https://example.com/a");
        document.IsInline.Should().BeTrue();
        document.Value.Should().Be("<p>a</p>");

        // The only public ways to make one are those two statics: a caller cannot hand a frame a
        // value that is an address AND a document, which is what the realizer's precedence was for.
        typeof(WebContent).GetConstructors().Should().BeEmpty(
            "the private constructor is what makes Url and Document the only two forms");

        Render(new WebFrame(url, "A")).Attributes.Should().NotContainKey("srcdoc");
        Render(new WebFrame(document, "A")).Attributes.Should().NotContainKey("src");
    }

    /// <summary>
    /// The checkout #1228 was written for: a payment provider's page that needs its script, its origin,
    /// its forms and the 3-D Secure window, and that offers the device's wallet only when the page hands
    /// it the payment.
    /// </summary>
    [Fact]
    public void ACheckoutHandedThePayment_LoosensItsSandbox_AndDelegatesThePayment()
    {
        var node = Render(new WebFrame(WebContent.Url("https://checkout.example.com/pay"), "Payment")
        {
            Sandbox = WebSandbox.Scripts | WebSandbox.SameOrigin | WebSandbox.Forms | WebSandbox.Popups | WebSandbox.Payment,
        });

        node.Attributes["sandbox"].Should().Be("allow-scripts allow-same-origin allow-forms allow-popups");
        node.Attributes["allow"].Should().Be("payment");
    }

    [Fact]
    public void AFrameHandedNothingOfThePages_WritesNoAllow()
    {
        Render(new WebFrame(WebContent.Url("/x"), "Plain")).Attributes.Should().NotContainKey("allow");
        Render(new WebFrame(WebContent.Url("/x"), "Locked") { Sandbox = WebSandbox.None })
            .Attributes.Should().NotContainKey("allow");
    }

    [Fact]
    public void APasskey_IsSigningInAndCreatingOne()
    {
        Render(new WebFrame(WebContent.Url("/sign-in"), "Sign in") { Sandbox = WebSandbox.Scripts | WebSandbox.Passkeys })
            .Attributes["allow"].Should().Be("publickey-credentials-get; publickey-credentials-create");
    }

    /// <summary>
    /// DERIVED from the enum: every flag is written, and in exactly one of the two attributes. A flag
    /// appended to <see cref="WebSandbox"/> without a word in the realizer would otherwise be accepted
    /// by the compiler and dropped by the page.
    /// </summary>
    [Fact]
    public void EveryFlag_IsWrittenInExactlyOneOfTheTwoAttributes()
    {
        var offences = new List<string>();
        foreach (var flag in Enum.GetValues<WebSandbox>().Where(flag => flag != WebSandbox.None))
        {
            var attributes = Render(new WebFrame(WebContent.Url("/x"), "Frame") { Sandbox = flag }).Attributes;
            var loosens = attributes["sandbox"] is { Length: > 0 };
            var delegates = attributes.ContainsKey("allow");
            if (loosens == delegates)
                offences.Add($"{flag}: {(loosens ? "written in both attributes" : "written in neither")}");
        }

        offences.Should().BeEmpty("each flag either loosens the frame's isolation or hands it something of the page's");
    }

    /// <summary>
    /// The two halves of the web target, pinned against each other: the server writes the frame before
    /// hydration and <c>lowering/web-frame.ts</c> writes it after, and a capability one half hands over and the
    /// other does not is a wallet that appears until the page finishes loading. Every flag alone, the
    /// default, the locked frame and every flag at once. Regenerate with
    /// <c>EQ_UPDATE_WEB_FRAME_ATTRIBUTES=1</c>; <c>lowering.spec.ts</c> reads the file.
    /// </summary>
    [Fact]
    public void TheAttributesArePinnedForTheBrowsersHalf()
    {
        var all = Enum.GetValues<WebSandbox>().Aggregate(WebSandbox.None, (combined, flag) => combined | flag);
        var cases = Enum.GetValues<WebSandbox>().Append(all).Distinct();
        var table = new SortedDictionary<int, FrameAttributes>();
        foreach (var sandbox in cases)
        {
            var attributes = Render(new WebFrame(WebContent.Url("/x"), "Frame") { Sandbox = sandbox }).Attributes;
            table[(int)sandbox] = new FrameAttributes(attributes["sandbox"]!, attributes.GetValueOrDefault("allow"));
        }

        var json = FixtureJson.Write(table.ToDictionary(entry => entry.Key.ToString(), entry => entry.Value));
        var path = FixturePath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_WEB_FRAME_ATTRIBUTES") == "1")
        {
            File.WriteAllText(path, json);
            return;
        }

        File.Exists(path).Should().BeTrue(
            "the browser's half asserts against this; generate it with EQ_UPDATE_WEB_FRAME_ATTRIBUTES=1");
        File.ReadAllText(path).Should().Be(json,
            "the frame's attributes changed; regenerate with EQ_UPDATE_WEB_FRAME_ATTRIBUTES=1 and change the browser's lowering too");
    }

    /// <summary>
    /// A frame that talks (<see cref="WebFrame.OnMessage"/> or <see cref="WebFrame.Post"/>) and whose
    /// document has no origin of its own is refused, naming the fix (#2078). Without
    /// <see cref="WebSandbox.SameOrigin"/> the browser gives the document an opaque origin, so no
    /// message it posts can be traced to the frame's address and none can be addressed to it: the
    /// channel used to hear and send nothing, in silence, under the factory's default sandbox.
    /// </summary>
    [Fact]
    public void AFrameThatTalks_WithoutItsOrigin_IsRefused_NamingTheFix()
    {
        var talking = new WebFrame(WebContent.Url("https://site.example/edit"), "Site") { OnMessage = _ => { } };

        var render = () => Render(talking);

        render.Should().Throw<InvalidOperationException>()
            .WithMessage("*WebSandbox.SameOrigin*")
            .WithMessage("*OnMessage*Post*");
    }

    /// <summary>
    /// A document handed over whole has no origin of its own a message could be traced to, whatever its
    /// sandbox: a frame that talks to one is refused too, rather than given no channel in silence.
    /// </summary>
    [Fact]
    public void AnInlineDocumentThatTalks_IsRefused_NamingTheFix()
    {
        var talking = new WebFrame(WebContent.Document("<p>hi</p>"), "Preview")
        {
            Sandbox = WebSandbox.Scripts | WebSandbox.SameOrigin,
            Post = new FramePost(1, "refresh", ""),
        };

        var render = () => Render(talking);

        render.Should().Throw<InvalidOperationException>().WithMessage("*WebContent.Url*");
    }

    [Fact]
    public void AFrameThatTalks_WithItsOrigin_IsWritten()
    {
        var node = Render(new WebFrame(WebContent.Url("https://site.example/edit"), "Site")
        {
            Sandbox = WebSandbox.Scripts | WebSandbox.SameOrigin,
            OnMessage = _ => { },
            Post = new FramePost(1, "refresh", ""),
        });

        node.Attributes["src"].Should().Be("https://site.example/edit");
    }

    /// <summary>
    /// The refusals, pinned for the browser's half: the server refuses a frame before hydration and
    /// <c>lowering/web-frame.ts</c> after it, and a frame one half writes and the other refuses is a page that
    /// renders until it hydrates. Every sandbox the channel's rule reads, by address and inline, quiet,
    /// hearing and posting. Regenerate with <c>EQ_UPDATE_WEB_FRAME_ATTRIBUTES=1</c>;
    /// <c>frame-channel.spec.ts</c> reads the file.
    /// </summary>
    [Fact]
    public void TheChannelRefusalsArePinnedForTheBrowsersHalf()
    {
        var cases = new List<FrameChannelCase>();
        foreach (var sandbox in new[] { WebSandbox.None, WebSandbox.Scripts, WebSandbox.SameOrigin, WebSandbox.Scripts | WebSandbox.SameOrigin })
        foreach (var inline in new[] { false, true })
        foreach (var talks in new[] { "none", "onMessage", "post" })
        {
            var frame = new WebFrame(inline ? WebContent.Document("<p>hi</p>") : WebContent.Url("https://site.example/edit"), "Frame")
            {
                Sandbox = sandbox,
                OnMessage = talks == "onMessage" ? _ => { } : null,
                Post = talks == "post" ? new FramePost(1, "refresh", "") : null,
            };
            string? refusal = null;
            try
            {
                Render(frame);
            }
            catch (InvalidOperationException refused)
            {
                refusal = refused.Message;
            }
            cases.Add(new FrameChannelCase((int)sandbox, inline, talks, refusal));
        }

        var json = FixtureJson.Write(cases);
        var path = FixturePath("web-frame-channel.fixture.json");
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_WEB_FRAME_ATTRIBUTES") == "1")
        {
            File.WriteAllText(path, json);
            return;
        }

        File.Exists(path).Should().BeTrue(
            "the browser's half asserts against this; generate it with EQ_UPDATE_WEB_FRAME_ATTRIBUTES=1");
        File.ReadAllText(path).Should().Be(json,
            "the frame's channel refusals changed; regenerate with EQ_UPDATE_WEB_FRAME_ATTRIBUTES=1 and change the browser's lowering too");
    }

    /// <summary>One frame of the channel's fixture, under the names the browser's half reads.</summary>
    private sealed record FrameChannelCase(
        [property: System.Text.Json.Serialization.JsonPropertyName("sandbox")] int Sandbox,
        [property: System.Text.Json.Serialization.JsonPropertyName("inline")] bool Inline,
        [property: System.Text.Json.Serialization.JsonPropertyName("talks")] string Talks,
        [property: System.Text.Json.Serialization.JsonPropertyName("refusal")] string? Refusal);

    /// <summary>A frame's two attributes as the fixture holds them, under the names the browser's half
    /// reads.</summary>
    private sealed record FrameAttributes(
        [property: System.Text.Json.Serialization.JsonPropertyName("sandbox")] string Sandbox,
        [property: System.Text.Json.Serialization.JsonPropertyName("allow")] string? Allow);

    private static string FixturePath(string file = "web-frame-attributes.fixture.json", [CallerFilePath] string sourcePath = "")
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));
        return Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src", "shared", file);
    }

    /// <summary>
    /// A frame whose content is the struct's own default draws neither attribute, which is what
    /// the two nullable strings did when both were null. <c>default(WebContent)</c> is the one
    /// value the private constructor cannot stop, so the realizer still guards on emptiness rather
    /// than writing <c>src=""</c>.
    /// </summary>
    [Fact]
    public void TheDefaultContentDrawsNeitherAttribute()
    {
        var node = Render(new WebFrame(default, "Empty"));

        node.Attributes.Should().NotContainKey("src");
        node.Attributes.Should().NotContainKey("srcdoc");
        node.Attributes["title"].Should().Be("Empty");
    }
}
