- **2026-12-27 · A component loads its data before the server builds it** (#3117). The server built a component to find out
  whether it loads data, asked it, and built it again with the same instance, so an editor a page kept in a field was the one it
  had opened over an empty text, and the file came with the browser's scripts. The frame that finds one leaves its place empty
  now, and the next builds it for the first time, from its data: the layout, then the page where the layout places it, then what
  the page composes, on a request, for a navigation and in the component tester. What an `AnimatedBuilder` answers stays with its
  position too, so a component that loads in it is drawn with its data, where the server drew its defaults.
