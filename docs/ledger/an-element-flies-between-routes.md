- **2026-12-23 · A picture flies from a list to the page it opens**: an element shown by two screens vanished from one and
  appeared in the other, on both targets. `Hero(tag, child, motion, path, shuttle, placeholder)` wraps any child, and
  when one commit takes away the Hero of a tag and brings another somewhere else, its picture flies between the two
  boxes, over everything the screen draws. A commit is a page navigation in the browser or any build that swaps two
  screens, where Flutter's flies between routes of its `Navigator` alone. Which Heroes fly, where the box is at a time
  and what a flight turned halfway starts from are written once in C# (`HeroFlights`) and transpiled, and the
  conformance suite holds both sides to the same boxes. The browser flies it on the runtime's frame ticker and not on
  View Transitions, which must start before the change they animate, while a Hero learns that it flies after it. The
  duration is a role a theme states, `IAppTheme.MotionRoles.Flight`: 300 ms by default and 500 ms in `MaterialTheme`,
  Material's own for a container that transforms. Beside it, a picture Photon draws again elsewhere is cut where it lands:
  its baked clip moved by the offset's translation alone, which the leaning copy of a carried item had drawn wrong since
  [#1537](https://github.com/eQuantic/equantic-ui/issues/1537). Proposed and archived through OpenSpec
  (`openspec/specs/motion`), [#1561](https://github.com/eQuantic/equantic-ui/issues/1561).
