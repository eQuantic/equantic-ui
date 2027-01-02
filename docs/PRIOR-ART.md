# Prior art: how Flutter, Blazor and .NET MAUI built it

Before a feature is designed, read how three projects solved the same problem, in their documentation **and in their
source**. Flutter is where the vocabulary came from, Blazor is the .NET web framework an app would otherwise choose, and
.NET MAUI is .NET's own cross-platform UI. Their answers have been tested exhaustively, by more apps than this SDK will
see for years. Reading their internals is how we find the questions they already answered, the cases they found the
hard way, and the shape that survived.

**Flutter comes first.** The vocabulary came from it and the SDK follows its design, so its answer is read first and
weighs most. Blazor and MAUI are read after it: Blazor mostly for what is the web's or .NET's own (render batches,
prerendering, circuits, forms), MAUI for the platform bridge. Where they differ from Flutter, the design says why the
difference is worth following; agreeing with them over Flutter is never the default.

Start from [FLUTTER-PARITY.md](FLUTTER-PARITY.md): our own verdict on each Flutter concept (SAME, DIFFERENT, PARTIAL,
GAP), measured against this tree and pinned by `FlutterParityPinTests`. It answers "how does Flutter solve this?" for
what we already compared. This page is the next step, where that answer stops: how the three projects built it, in
their own source.

The rule, in [PRINCIPLES.md](PRINCIPLES.md) §6:

- **Inspiration, never copied code.** Flutter is BSD-3-Clause and Blazor and MAUI are MIT, with notices of their own.
  What we take is the idea, written again in this SDK's terms, never a file, a function or a test.
- **A feature's design opens with its prior art.** It cites the FLUTTER-PARITY row where one applies, and says what
  each project does, why it got there (the issue or the design document behind it, when there is one), what that
  costs the people who use it, and what this design does better or differently. "Flutter does X, so we do X" is not
  an argument. A deliberate difference is defended on its merits.
- **Read the source when the docs stop.** A link below names a file. For one file, `gh api` reads it. To walk a
  subsystem, a shallow sparse clone under `.tools/reference/` (`git clone --depth 1 --filter=blob:none --sparse`, then
  `git sparse-checkout set <folder>`) keeps it off the build.

The links name each project's default branch, so a file can move. They were checked on 2026-12-14. When one breaks,
fix it here in the same change that found it.

## The projects

| | Flutter | Blazor | .NET MAUI |
|---|---|---|---|
| Source | [flutter/flutter](https://github.com/flutter/flutter) (framework: `packages/flutter/lib/src`) | [dotnet/aspnetcore](https://github.com/dotnet/aspnetcore) (`src/Components`) | [dotnet/maui](https://github.com/dotnet/maui) (`src/Core`, `src/Controls`) |
| Architecture | [The framework's architecture](https://github.com/flutter/flutter/blob/master/docs/about/The-Framework-architecture.md), [architectural overview](https://docs.flutter.dev/resources/architectural-overview), [Inside Flutter](https://docs.flutter.dev/resources/inside-flutter) | [Components' ARCHITECTURE.md](https://github.com/dotnet/aspnetcore/blob/main/src/Components/ARCHITECTURE.md), [rendering](https://learn.microsoft.com/aspnet/core/blazor/components/rendering) | [Handlers](https://learn.microsoft.com/dotnet/maui/user-interface/handlers/), [design notes](https://github.com/dotnet/maui/tree/main/docs/design) |
| How they decide | [Design documents](https://github.com/flutter/flutter/blob/master/docs/contributing/Design-Documents.md), [style guide](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md) | [aspnetcore's issues labelled `area-blazor`](https://github.com/dotnet/aspnetcore/issues?q=label%3Aarea-blazor) | [MAUI's specs](https://github.com/dotnet/maui/tree/main/docs/specs) |
| API reference | [api.flutter.dev](https://api.flutter.dev) | [Microsoft.AspNetCore.Components](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.components) | [Microsoft.Maui](https://learn.microsoft.com/dotnet/api/microsoft.maui) |

## By area

### Rebuilding only what changed

The element tree that persists between builds, and what lets a build skip a subtree whose configuration did not change.

- Flutter: [`framework.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/framework.dart)
  (`Element.updateChild`, `Element.rebuild`, `BuildOwner.buildScope`, `Widget.canUpdate`, `InheritedElement`).
- Blazor: the skip is in the diff,
  [`RenderTreeDiffBuilder.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RenderTree/RenderTreeDiffBuilder.cs)
  (a retained child component is not given its parameters again when they did not change), through
  [`ParameterView.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/ParameterView.cs)
  (`DefinitelyEquals`) and
  [`ChangeDetection.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/ChangeDetection.cs)
  (when a parameter counts as unchanged); a component's own say is
  [`ComponentBase.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/ComponentBase.cs)
  (`SetParametersAsync`, `ShouldRender`), and its state is
  [`ComponentState.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/Rendering/ComponentState.cs).
- Docs: [Flutter's performance best practices](https://docs.flutter.dev/perf/best-practices),
  [Blazor's rendering performance](https://learn.microsoft.com/aspnet/core/blazor/performance/rendering).

### Diffing and patching the DOM

- Blazor: [`RenderTreeDiffBuilder.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RenderTree/RenderTreeDiffBuilder.cs)
  (sequence numbers, keyed moves),
  [`RenderTreeBuilder.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/Rendering/RenderTreeBuilder.cs),
  [`Renderer.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RenderTree/Renderer.cs)
  (the render queue and batches),
  [`RenderBatchBuilder.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/Rendering/RenderBatchBuilder.cs);
  in the browser, [`BrowserRenderer.ts`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Rendering/BrowserRenderer.ts)
  and [`LogicalElements.ts`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Rendering/LogicalElements.ts),
  and [DOM merging](https://github.com/dotnet/aspnetcore/tree/main/src/Components/Web.JS/src/Rendering/DomMerging) for
  enhanced navigation.

### Layout

- Flutter: [`object.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/object.dart)
  (`RenderObject`, `PipelineOwner`, relayout boundaries),
  [`box.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/box.dart),
  [`flex.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/flex.dart),
  [`stack.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/stack.dart),
  [`layout_builder.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/layout_builder.dart);
  docs: [understanding constraints](https://docs.flutter.dev/ui/layout/constraints).
- MAUI: [`ILayoutManager.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Layouts/ILayoutManager.cs),
  [`GridLayoutManager.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Layouts/GridLayoutManager.cs),
  [`Flex.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Layouts/Flex.cs),
  [layout design note](https://github.com/dotnet/maui/blob/main/docs/design/layout.md);
  docs: [custom layouts](https://learn.microsoft.com/dotnet/maui/user-interface/layouts/custom).

### Scrolling, slivers and virtualization

- Flutter: [`scrollable.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/scrollable.dart),
  [`scroll_view.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/scroll_view.dart),
  [`viewport.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/viewport.dart),
  [`sliver.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/sliver.dart),
  [`sliver_multi_box_adaptor.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/sliver_multi_box_adaptor.dart),
  [`sliver_persistent_header.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/sliver_persistent_header.dart);
  docs: [slivers](https://docs.flutter.dev/ui/layout/scrolling/slivers).
- Blazor: [`Virtualize.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web/src/Virtualization/Virtualize.cs),
  [`Virtualize.ts`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Virtualize.ts),
  [QuickGrid](https://github.com/dotnet/aspnetcore/tree/main/src/Components/QuickGrid);
  docs: [virtualization](https://learn.microsoft.com/aspnet/core/blazor/components/virtualization).
- MAUI: [scrollview design note](https://github.com/dotnet/maui/blob/main/docs/design/scrollview.md).

### Pointer input and gestures

- Flutter: [`hit_test.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/gestures/hit_test.dart),
  [`arena.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/gestures/arena.dart) (the
  gesture arena), [`recognizer.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/gestures/recognizer.dart),
  [`monodrag.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/gestures/monodrag.dart),
  [`velocity_tracker.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/gestures/velocity_tracker.dart),
  [`gesture_detector.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/gesture_detector.dart),
  [`ink_well.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/material/ink_well.dart) (whose
  press shows, where one stands in another);
  docs: [gestures](https://docs.flutter.dev/ui/interactivity/gestures).
- Blazor: [the browser's event delegation](https://github.com/dotnet/aspnetcore/tree/main/src/Components/Web.JS/src/Rendering/Events).
- MAUI: [gesture dispatch for platform backends](https://github.com/dotnet/maui/blob/main/docs/design/GestureDispatchForPlatformBackends.md).

### Focus and the keyboard

- Flutter: [`focus_manager.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/focus_manager.dart),
  [`focus_scope.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/focus_scope.dart),
  [`focus_traversal.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/focus_traversal.dart),
  [`shortcuts.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/shortcuts.dart),
  [`actions.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/actions.dart);
  docs: [focus](https://docs.flutter.dev/ui/interactivity/focus).
- Blazor: [`FocusOnNavigate.ts`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Rendering/FocusOnNavigate.ts).

### Semantics and accessibility

- Flutter: [`semantics.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/semantics/semantics.dart)
  (the semantics tree, `SemanticsConfiguration`, merging),
  [`proxy_box.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/proxy_box.dart)
  (`RenderSemanticsAnnotations`); docs: [accessibility](https://docs.flutter.dev/ui/accessibility-and-internationalization/accessibility).
- MAUI: [accessibility](https://learn.microsoft.com/dotnet/maui/fundamentals/accessibility).

### Animation and the frame

- Flutter: [`scheduler/binding.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/scheduler/binding.dart)
  (frame phases, `scheduleFrame`), [`ticker.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/scheduler/ticker.dart),
  [`animation_controller.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/animation/animation_controller.dart),
  [`curves.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/animation/curves.dart),
  [`implicit_animations.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/implicit_animations.dart),
  [`transitions.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/transitions.dart)
  (`AnimatedBuilder`); docs: [animations](https://docs.flutter.dev/ui/animations).
- MAUI: [`Animation.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/Animation.cs).

### State that flows down the tree

- Flutter: [`inherited_model.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/inherited_model.dart),
  [`inherited_notifier.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/inherited_notifier.dart),
  [`value_listenable_builder.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/value_listenable_builder.dart);
  docs: [state management](https://docs.flutter.dev/data-and-backend/state-mgmt/intro).
- Blazor: [`CascadingValue.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/CascadingValue.cs),
  [`CascadingValueSource.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/CascadingValueSource.cs);
  docs: [cascading values](https://learn.microsoft.com/aspnet/core/blazor/components/cascading-values-and-parameters).
- MAUI: [`BindableObject.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/BindableObject.cs),
  [`BindableProperty.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/BindableProperty.cs).

### Navigation and routing

- Flutter: [`navigator.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/navigator.dart),
  [`router.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/router.dart),
  [`overlay.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/overlay.dart);
  docs: [navigation](https://docs.flutter.dev/ui/navigation).
- Blazor: [`Router.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/Routing/Router.cs),
  [`RouteTableFactory.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/Routing/RouteTableFactory.cs),
  [`NavigationManager.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/NavigationManager.cs);
  docs: [routing](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing).

### Text input and editing

- Flutter: [`editable_text.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/editable_text.dart),
  [`editable.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/editable.dart),
  [`text_input.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/services/text_input.dart),
  [`autofill.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/autofill.dart).

### A code editor and what it knows of a language

None of the three has a code editor. The ones read for ours are these, and [CODE-EDITOR-PLAN.md](CODE-EDITOR-PLAN.md) says what each
part took from them.

- VS Code: [`editor/contrib`](https://github.com/microsoft/vscode/tree/main/src/vs/editor/contrib), a folder for each thing the
  editor does, such as [`suggest`](https://github.com/microsoft/vscode/tree/main/src/vs/editor/contrib/suggest).
- C#: Roslyn's [`CompletionService.cs`](https://github.com/dotnet/roslyn/blob/main/src/Features/Core/Portable/Completion/CompletionService.cs),
  its own [language server](https://github.com/dotnet/roslyn/tree/main/src/LanguageServer/Protocol), and
  [OmniSharp](https://github.com/OmniSharp/omnisharp-roslyn), which asks the public services alone.
- Dart: [DartPad](https://github.com/dart-lang/dart-pad), over the [analysis server](https://github.com/dart-lang/sdk/tree/main/pkg/analysis_server).
- An entry that writes away from the caret: the protocol's
  [`additionalTextEdits`](https://microsoft.github.io/language-server-protocol/specifications/lsp/3.17/specification/#textDocument_completion),
  VS Code's [`suggestController.ts`](https://github.com/microsoft/vscode/blob/main/src/vs/editor/contrib/suggest/browser/suggestController.ts), which
  writes them before the entry and holds the view, and Roslyn's
  [`ImportCompletionItem.cs`](https://github.com/dotnet/roslyn/blob/main/src/Features/Core/Portable/Completion/Providers/ImportCompletionProvider/ImportCompletionItem.cs),
  which lists what a file does not import after what it does.
- A page that asks a server: [MirrorSharp](https://github.com/ashmind/mirrorsharp), the editor of SharpLab, over a socket for each editor, and
  Blazor's [`CircuitOptions.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Server/src/CircuitOptions.cs) for what a server
  keeps of a page, and for how long.

### Theming and a component's own style

- Flutter: [`theme_data.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/material/theme_data.dart),
  [`button_style.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/material/button_style.dart),
  [`color_scheme.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/material/color_scheme.dart),
  [`widget_state.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/widget_state.dart);
  docs: [themes](https://docs.flutter.dev/cookbook/design/themes).
- MAUI: [`VisualStateManager.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/VisualStateManager.cs),
  [`AppThemeBinding.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/AppThemeBinding.cs).

### Images

- Flutter: [`image.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/rendering/image.dart)
  (`RenderImage._sizeForConstraints`: the smallest size the constraints allow until the picture is decoded);
  docs: [`Image`](https://api.flutter.dev/flutter/widgets/Image-class.html),
  [`AspectRatio`](https://api.flutter.dev/flutter/widgets/AspectRatio-class.html),
  [`FittedBox`](https://api.flutter.dev/flutter/widgets/FittedBox-class.html),
  [`ResizeImage`](https://api.flutter.dev/flutter/painting/ResizeImage-class.html).
- MAUI: [`ImageHandler.Android.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Handlers/Image/ImageHandler.Android.cs),
  [`ImageHandler.iOS.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Handlers/Image/ImageHandler.iOS.cs)
  (the measure waits for the file); docs: [`Image`](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/image).
- Blazor: [`Image.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Media/src/Image.cs), an `<img>` whose
  sizes are the app's HTML and CSS.
- A build that reads a picture's size: [Next.js `Image`](https://nextjs.org/docs/app/api-reference/components/image),
  [Astro images](https://docs.astro.build/en/guides/images/).

### Forms and validation

- Flutter: [`form.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/form.dart).
- Blazor: [`EditContext.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Forms/src/EditContext.cs),
  [`FieldIdentifier.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Forms/src/FieldIdentifier.cs),
  [`ValidationMessageStore.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Forms/src/ValidationMessageStore.cs);
  docs: [forms](https://learn.microsoft.com/aspnet/core/blazor/forms/).

### A message for an inbox

What renders a component for a mail client, and how it fits a phone and Word's engine at once.

- Flutter: nothing of its own.
- Blazor: a component rendered to a string,
  [Render Razor components outside of ASP.NET Core](https://learn.microsoft.com/aspnet/core/blazor/components/render-components-outside-of-aspnetcore),
  which is the page's markup, with no table and no width of a message.
- .NET MAUI: [`IEmail`](https://learn.microsoft.com/dotnet/maui/platform-integration/communication/email), which hands a text to the
  phone's mail app.
- Outside the three, since a message is all they do: MJML's
  [`mj-section`](https://github.com/mjmlio/mjml/blob/master/packages/mjml-section/src/index.js) (a `max-width`, and a table of 600 in a comment
  only Word's engine reads) and React Email's
  [`Container`](https://github.com/resend/react-email/blob/canary/packages/react-email/src/components/container/container.tsx) (one table of
  100% with a `max-width`).
- What each client reads: [Can I email](https://www.caniemail.com) and [Gmail's list](https://developers.google.com/gmail/design/css).

### Server rendering, hydration and streaming

- Blazor: [`EndpointHtmlRenderer.Prerendering.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Endpoints/src/Rendering/EndpointHtmlRenderer.Prerendering.cs),
  [`EndpointHtmlRenderer.Streaming.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Endpoints/src/Rendering/EndpointHtmlRenderer.Streaming.cs),
  [`StreamingRendering.ts`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Rendering/StreamingRendering.ts),
  the circuit in [`CircuitHost.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Server/src/Circuits/CircuitHost.cs);
  docs: [prerendering](https://learn.microsoft.com/aspnet/core/blazor/components/prerender),
  [render modes](https://learn.microsoft.com/aspnet/core/blazor/components/render-modes),
  [state management](https://learn.microsoft.com/aspnet/core/blazor/state-management).

### The platform bridge

- MAUI: [`PropertyMapper.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/PropertyMapper.cs),
  [`CommandMapper.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/CommandMapper.cs),
  [`ElementHandler.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Handlers/Element/ElementHandler.cs),
  [`ViewHandler.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Handlers/View/ViewHandler.cs),
  [handler resolution](https://github.com/dotnet/maui/blob/main/docs/design/HandlerResolution.md).
- Flutter: [`platform_channel.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/services/platform_channel.dart);
  docs: [platform channels](https://docs.flutter.dev/platform-integration/platform-channels).
- Blazor: [JS interop](https://github.com/dotnet/aspnetcore/tree/main/src/Components/Web.JS/src/JSInterop).

## The developer surface

The [architecture review](../.claude/skills/architecture-review/SKILL.md) asks its questions of what an app touches,
and reads how the three projects answered each one. The sections above are by feature. This one is by the review's
question, and names the files the 1.0 review's trial round read. Flutter has no answer for some of them: it has no
dependency container, no middleware pipeline and no MSBuild. The review then says so in its Prior art line, and reads
Blazor and MAUI.

To read one of these files, `gh api "repos/<owner>/<repo>/contents/<path>" -H "Accept: application/vnd.github.raw"`.
To find a file, `gh search code "<a name in it>" --repo <owner>/<repo>`, before guessing its path: a guessed path
answers 404.

### Who may derive, and how a type says so

- Flutter: [`framework.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/framework.dart)
  marks what a subclass overrides and must call, `State.initState` being `@protected` and `@mustCallSuper`. The
  annotations are `package:meta`'s, in [`meta.dart`](https://github.com/dart-lang/sdk/blob/main/pkg/meta/lib/meta.dart)
  (`protected`, `mustCallSuper`, `nonVirtual`, `visibleForOverriding`), and
  [`foundation.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/foundation.dart) re-exports
  them, so a file that imports the foundation library has them.
- Blazor: [`RouteAttribute.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RouteAttribute.cs),
  the attribute a page writes, is `public sealed class`.
- MAUI: [`MauiAppBuilder.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Hosting/MauiAppBuilder.cs) is
  `public sealed class MauiAppBuilder : IHostApplicationBuilder`.

### An interface an app replaces, and one that grows

- Flutter: [`plugin_platform_interface.dart`](https://github.com/flutter/packages/blob/main/packages/plugin_platform_interface/lib/plugin_platform_interface.dart),
  in `flutter/packages`. `PlatformInterface.verify` makes an implementation `extends` the interface rather than
  `implements` it, so a method added to the interface breaks no implementation.
- MAUI: Essentials gives each capability an interface and a static class whose `Default` answers it, in its
  `*.shared.cs` files:
  [`Geolocation.shared.cs`](https://github.com/dotnet/maui/blob/main/src/Essentials/src/Geolocation/Geolocation.shared.cs)
  (`IGeolocation`, whose `GetLocationAsync` takes a `CancellationToken`),
  [`Clipboard.shared.cs`](https://github.com/dotnet/maui/blob/main/src/Essentials/src/Clipboard/Clipboard.shared.cs) and
  [`FilePicker.shared.cs`](https://github.com/dotnet/maui/blob/main/src/Essentials/src/FilePicker/FilePicker.shared.cs).
- Blazor: [`RenderTreeFrame.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Components/src/RenderTree/RenderTreeFrame.cs)
  is public, and its documentation says the types of its namespace are not recommended outside Blazor and will change.
  That is how Blazor keeps a seam its own packages read out of what it promises.

### What the SDK registers, and in which order an app calls it

- Flutter: no equivalent.
- Blazor: [`RazorComponentsServiceCollectionExtensions.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Endpoints/src/DependencyInjection/RazorComponentsServiceCollectionExtensions.cs).
  `AddRazorComponents` registers with `TryAdd` and `TryAddEnumerable` throughout, applies its options through
  `services.Configure` and an `IPostConfigureOptions`, and returns a builder for what comes next.
- ASP.NET Core: [`EndpointMiddleware.cs`](https://github.com/dotnet/aspnetcore/blob/main/src/Http/Routing/src/EndpointMiddleware.cs).
  An endpoint that carries authorization metadata, reached without the authorization middleware, throws, and the
  message says to call `app.UseAuthorization()` and where.
- MAUI: [`MauiAppBuilder.cs`](https://github.com/dotnet/maui/blob/main/src/Core/src/Hosting/MauiAppBuilder.cs). One
  builder holds `Services`, `Logging` and `Configuration`, and `ConfigureContainer` says in its documentation that a
  second call replaces the first.

### Names, state and what a developer sees when they get it wrong

- Flutter's [style guide](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md):
  [canonical terminology](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md#canonical-terminology),
  [avoid secret (or global) state](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md#avoid-secret-or-global-state),
  [avoid exposing API oceans](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md#avoid-exposing-api-oceans),
  [start designing APIs from the closest point to the developer](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md#start-designing-apis-from-the-closest-point-to-the-developer),
  [error messages should be useful](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md#error-messages-should-be-useful),
  [guidelines for extensions](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md#guidelines-for-extensions)
  and [avoid using @visibleForTesting](https://github.com/flutter/flutter/blob/master/docs/contributing/Style-guide-for-Flutter-repo.md#avoid-using-visiblefortesting).
- ASP.NET Core: the exception of `EndpointMiddleware.cs`, above, which names the call that is missing.

### What an app writes outside C#

- Flutter: no equivalent for MSBuild. An app configures its build in `pubspec.yaml`.
- MAUI: [`Microsoft.Maui.Sdk.Before.targets`](https://github.com/dotnet/maui/blob/main/src/Workload/Microsoft.Maui.Sdk/Sdk/Microsoft.Maui.Sdk.Before.targets).
  What the SDK sets for itself starts with an underscore (`_SingleProjectRIDRequired`), and what an app sets does not
  (`SingleProject`).

## The semantics eqc reproduces

eqc translates C# so that it answers what .NET answers. The authority for that is .NET itself, measured
([PROVING.md](PROVING.md)), and its source says why:

- [dotnet/runtime](https://github.com/dotnet/runtime): [`Decimal.DecCalc.cs`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Private.CoreLib/src/System/Decimal.DecCalc.cs),
  [`Number.Formatting.cs`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Private.CoreLib/src/System/Number.Formatting.cs),
  [`Dictionary.cs`](https://github.com/dotnet/runtime/blob/main/src/libraries/System.Private.CoreLib/src/System/Collections/Generic/Dictionary.cs),
  [System.Linq](https://github.com/dotnet/runtime/tree/main/src/libraries/System.Linq/src/System/Linq).
- [dotnet/roslyn](https://github.com/dotnet/roslyn): [the lowering](https://github.com/dotnet/roslyn/tree/main/src/Compilers/CSharp/Portable/Lowering);
  [dotnet/csharpstandard](https://github.com/dotnet/csharpstandard) for the language.
