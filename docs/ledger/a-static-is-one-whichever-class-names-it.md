- **2026-12-24 · A static is one, whichever class names it** (#2885): `Kid.Shared += "a"`, over a static that `Bag` declares and
  `Kid` inherits, wrote a property of its own on `Kid` in the browser, and the two answered apart from there on. It is named
  by the class that declares it, as a static of a base interface already was (#2655). A generic base waits for #2813, since
  its closed types have one twin.
