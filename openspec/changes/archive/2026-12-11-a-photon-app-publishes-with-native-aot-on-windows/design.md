# Design

## How Flutter solves it

Flutter ships ahead-of-time compiled apps as its only release mode on every target, so it has no matrix of
what trims. .NET does, and the platform's own answer to "is this safe to compile ahead of time" is the
`IL2xxx`/`IL3xxx` family: the trimmer and the native compiler each report what they could not prove. The row holds
that report, which is the platform's, rather than inventing a checker of ours.

## Which app

`samples/PhotonDesktop`, and not the `equantic-native` template. The template is the developer's path, but its
project says `Sdk="eQuantic.UI.Sdk.Native"` with a version stamped when the template is packed, so building it
needs the packed feed, which only a tag's gate has. The sample imports the same `Sdk.props` and `Sdk.targets` and the
same shell, publishes through the same targets, and covers far more of the surface: the component gallery, the
charts, the spreadsheet with its formulas, the code editor and text input, with IME. A trimmed app that passes
them has not dropped what a smaller one never reached. The template's own AOT publish is a row of its own, for the
release gate, where the feed exists.

## What a restore cannot be told

`-p:PublishAot=true` on the command line is a global property, and a global property reaches every project of the
graph. `GlobalPropertiesToRemove` strips it from the build's edges, and the SDK's tool edges already name it; but
NuGet's restore walks the graph before and apart from that, and it evaluated the two netstandard2.0 projects with
`PublishAot` true: NETSDK1207, "ahead-of-time compilation is not supported for the target framework". A project
cannot override a global property from its body, except by declaring it local (`TreatAsLocalProperty`), and then
what it sets is the answer. Both projects are tools, no native image is made of either, and `false` is true of
them. The edge to the generator also gains the stripping the other tool edges have, and `SkipGetTargetFrameworkProperties`
that goes with it.

## Counting the warnings

A publish reports a warning where it happens and again in its summary, so the identity of a warning is its code,
its source and its message, and the count is how many distinct ones a (code, source) holds. The source is the file the
warning names, relative to the repository and without its line (a line moves with every edit above it), or the tool
where it names none. The publish runs with `TrimmerSingleWarn=false`, so that a warning of an assembly is reported
one by one: by default the trimmer says only that an assembly "produced trim warnings", which a count cannot tell
apart. And with `TreatWarningsAsErrors=false`: the repository builds with it on, and the first warning would stop the
trimmer with the rest uncounted. What the baseline pins is the count, so a build that turns a warning into an error
is not the instrument.

The baseline may only shrink, as the repository's others: a warning above its count fails, and so does a line
above what the publish reports, so the list never keeps room for a warning that comes back; the regenerator
(`EQ_UPDATE_AOT_BASELINE=1`) writes a shorter list and refuses a longer one. It holds no entry today, because the
publish reports none.

A zero from a log that captured nothing says the same as a zero from a clean publish, so the log must say the native
compiler ran ("Generating native code") or the count is not trusted. The check was exercised in the condition it exists
for: a warning planted in the sample's own `Program.cs` behind a `#pragma` (which silences the compiler's analyzer and
not the trimmer's) is reported by the real publish in the shape the parser reads, and fails the job naming
`IL2026` and `IL3050` at `samples/PhotonDesktop/Program.cs`.

## Proving the image drew

A publish that ends is not an app that runs. The trimmer decides what the image holds, and what it dropped shows only
when the code that needed it runs: the first trimmed publish of this sample died at launch, saying no shell was
referenced. So the image is run, with `--Photon:MaxFrames 120`, which the window loop honours and then exits.

The proof is what the loop prints after its last frame, `[photon] frames presented: 120 through <backend>`, and only
a loop that ran that far writes it. An exit code of 0 proves nothing alone: a process that never started has none, and
one that opened and closed a window without drawing has 0. The check also reads the accessibility tree (a UI
Automation tree built through COM wrappers, which is where AOT is likeliest to break on Windows) and refuses a frame
summary that says a component's error boundary caught something: a window that drew a red box where a component was
presented its frames too.

The backend is Vulkan where the machine has a driver and the Reference backend where none does; a runner has none, and
the job summary says which one drew. Whether an executable is an image is read from what stands beside it: a managed
publish's executable is an apphost with its assembly next to it, and a Native AOT image has nothing.

## When it runs

A pull request runs the job when it touches what the publish is made of (the native track, the SDKs, the build's own
files, the job's), since the native publish is the longest of the checks a change to a web library can skip. A push
to main and a merge group always run it, which is where a change to a library the track only shares is met. The
classifier fails open: a diff it could not read runs the job.
