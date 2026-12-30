- **2026-12-27 · A record the server hands over as the base it derives from is refused where the browser asks which it is
  (#3179).** Found while #3050 made a cast check its value: a `Circle` prefetched into a `List<Shape>` was rebuilt on
  `Shape`'s twin, so an overridden member answered the base's, `is Circle` was false and the text and the equality were the
  base's, with nothing said. EQ2021 has refused that of a class since #2922, and `OwnState` left records out because a record's
  own map holds all of it. It holds all of the record its member names, not of one below. The rule reads a record as it reads a
  class now, for a prefetch and for a Server Action's answer, with what C# writes for a record counted (`==`, `Equals`, its text)
  and an order or a group by one of its members left alone.
