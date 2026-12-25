# Design

## Prior art

- **Flutter** has no server and no configuration file: what varies per environment is a compile-time definition
  (`--dart-define`), and a knob is one named constructor argument, which is the shape a switch takes here: one door.
- **Blazor**'s `RazorComponentsServiceOptions` is a sealed class of properties, one door each, handed to
  `services.Configure`, which any configuration source can bind. ASP.NET Core hands a lambda that needs the app's services
  the provider first (`AddHttpClient((services, client) => …)`), the order `ConfigureHtmlShell((services, shell) => …)`
  takes.
- **MAUI**'s `MauiAppBuilder` exposes the host's `Services` and `Configuration` and leaves every verb to an extension method
  named `Use…`, `Add…` or `Configure…`.

What we do beyond them: one rule over all of it, checked by reflection, so a member added against it fails by its name.

## The rule, and why each part

| What the app says | Shape | Why not another |
|---|---|---|
| on or off, or one value | a property | a method cannot be bound from configuration, and a pair of the two is two members for one setting |
| which feature, and with what | `Use…` | the app's own words for a choice, as ASP.NET's own |
| one more of a list | `Add…`, `Allow…` for a permission | a collection handed out can be cleared, replaced or read back |
| the settings of an object | `Configure…(Action<T>)` | a property beside it is a second door, and one read before the app's services are known answers half of it |

`ScanAssembly`, `RegisterServices` and `RegisterEndpoints` are actions and extension points for packages: nothing is
switched, chosen or listed. `HtmlShellOptions.HeadTags` stays readable: a package leaves out the script the app already
brings, and the tags are data an app cannot write through it.

## Configuration

`AddUI`'s lambda runs when `AddUI` is called, before the app has a configuration to read, and every `AddUI` call writes to the
one `UIOptions` (#2366). So the switches are not bound onto it. They are bound to a class of their own, `UISwitches`, one
nullable property each, and `UIOptions` keeps what the code said and what configuration said apart: a getter answers the
code's word, then configuration's, then the default. `UIOptions` is registered with a factory that reads configuration
into it the first time it is resolved, which the server's start does.

The alternatives: binding `UIOptions` itself would write configuration over the code, the wrong order, or need the lambda run
twice; handing `AddUI` the `IConfiguration` would be a second overload an app has to know of.

The theme's cookie, a container's settings and the optimizer's are whole objects, so they take .NET's own order:
`AddOptions<T>().BindConfiguration(section).Configure(code).ValidateOnStart()`. The optimizer's registration can be called
twice, by a library and by the app, so its section is bound by the first call alone: bound again, it would stand over what the
first call's code said. A container's are named by its id, and read
`Eq:Gtm` and then `Eq:Gtm:Containers:<id>`, so one deployment says one thing of every container or another of each.

.NET's binder adds to an array that already has elements. The optimizer's lists have defaults, so a list the section names is
emptied before the section is bound: `"Formats": ["image/png"]` was WebP and PNG, and WebP was tried first.

## The shell

A package writes the head from its own options, and those are known when configuration is. So the shell's lambdas are kept
and run when `UIOptions` is read, in the order they were added. The chart packages also have a `Use…` on the built
`WebApplication`, whose lambda runs at once on the shell that is already there. Reading the shell before the services exist
throws: an answer then would be a shell without what the app says.

## The image cache's folder

The system's temporary folder is shared by every user of a Linux machine, and what the cache holds is served as the app's
own pictures. So the default folder is named after the user the app runs as, made for that user alone (mode 0700), and one
of that name that is a link, open to others or somebody else's is passed over for a new one. A folder that cannot be
written costs the copies and never the picture.

## What stays public of the Server

A type is public because an app meets it. The test starts from the types an app names, each with what for, adds the settings
class of every section, and walks their public signatures: a public type it does not reach is the server's own. The issue
listed eleven types and one field; the walk added `ThemeCookie`, `CultureRouteMap`, `CultureRouteConstraint`,
`ServerActionRegistry`, `IServerRenderingService` and its `ServerRenderResult`, which no page of the wiki, sample or template
uses, and two of the eleven (`ServerActionsMiddleware`, `ServerActionRequest`) had already gone.
`ServerActionAuthorizationService` stays: an app that adds a rule of its own to who may call an action asks the SDK's first.

## Risks

- An app that read `options.HtmlShell` in its own lambda has to move that into `ConfigureHtmlShell`. The compiler says where.
- A copy cached under the old default is not read from the new one: the first request of each size is optimized again.
