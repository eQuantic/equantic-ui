- **2026-12-24 · A static is one, whichever class names it** (#2885): `Kid.Shared += "a"`, over a static that `Bag` declares and
  `Kid` inherits, wrote a property of its own on `Kid` in the browser, and the two answered apart from there on. A class that
  can be derived from writes the statics C# can write as accessors, which a derived class inherits, as one whose statics
  initialize in order already did (#417). A generic base waits for #2813, since its closed types have one twin.
