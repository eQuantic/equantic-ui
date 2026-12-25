- **2026-12-25 · What a component is passed in a service's place is the container's, or the build refuses it**: a Bug
  ([#2868](https://github.com/eQuantic/equantic-ui/issues/2868)). A component's twin takes its services from the browser's
  container, so the argument a call passes in a service's place is left out. `new Row(new Five(), "a")` drew with `Five` on
  the server and without it in the browser, and the build said nothing where the parameter was nullable. The build reads
  where the argument comes from: one the code made, or the container's of another service, is EQ2116, whether the service is
  registered or not, and so is one it cannot tell of where it reads no registration of the service. The error names the
  parameter and both ways out, `[NotAService]` and a registration. A component whose primary constructor takes nothing
  hands its base's clause now: `class Save() : Titled("Save")` built its base with no title. Proposed and archived through OpenSpec (`openspec/specs/app-services`).
