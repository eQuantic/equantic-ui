## ADDED Requirements

### Requirement: A Hero flies from the box it left to the box it arrives at

A `Hero(tag, child, motion, path, shuttle, placeholder)` SHALL lay out and draw its child where it stands, and SHALL
add no box of its own: the server SHALL render its child alone. When one commit takes away the Hero showing a tag and
shows another Hero of the same tag at another position (a page navigation on the web, a build that switches screens on
either target), a shuttle SHALL fly from the departed Hero's last box to the arriving Hero's box, on Photon and in the
browser. The in-flight box at a frame SHALL be the arriving Hero's `path` (`FlightPath.Straight` when it is null)
evaluated between the departed box and the destination's box at `x`, where `x` is a `CurveSimulation` from 0 to 1 over
the flight's motion, and the frame at which the simulation is done SHALL draw the arriving Hero in place and no
shuttle.

#### Scenario: A picture flies from a list to its detail

- **WHEN** a screen shows `Hero("photo-7", child)` at the box (16, 100, 48, 48), a build replaces that screen with one
  showing `Hero("photo-7", child, new MotionSpec(200, Curve.Standard))` at (0, 0, 400, 240), and frames are drawn at
  0, 100 and 200 ms after that build
- **THEN** the shuttle is drawn at (16, 100, 48, 48), at `Rect.Lerp` of the two boxes at `Curve.Standard.Ease(0.5)`,
  and not at all at 200 ms, where the arriving Hero is drawn at (0, 0, 400, 240), on Photon and in the browser

#### Scenario: A page navigation flies its picture in a browser

- **WHEN** the dashboard sample's `/gallery` page, whose items wrap their picture in `Hero($"photo-{id}", …)`, is
  pressed on its seventh item, and the router shows `/gallery/7`, whose header is `Hero("photo-7", …)`
- **THEN** a shuttle is drawn over the page between the item's box and the header's for the length of the motion,
  the header is drawn in place when it ends, and going back flies the picture from the header to the item

#### Scenario: The server draws the child alone

- **WHEN** a page holding `Hero("photo-7", Image("/p/7.jpg"))` is rendered on the server
- **THEN** the HTML holds the image's element where a page without the Hero would hold it, with no element and no
  attribute added for the Hero

### Requirement: A flight follows its destination while it moves

A flight SHALL read its destination's box on every frame, and the in-flight box SHALL lerp toward the box read at
that frame.

#### Scenario: The router scrolls after the swap

- **WHEN** a forward navigation shows a destination Hero at y = 900 and the router then scrolls the page to its top,
  moving the destination to y = 0, before the flight's first frame
- **THEN** the flight lands at y = 0, and no frame draws the shuttle past it toward y = 900

#### Scenario: A destination moved mid-flight

- **WHEN** a 200 ms flight's destination moves by 300 points at 100 ms
- **THEN** the frame at 150 ms draws the lerp toward the moved box, and the flight lands on the moved box at 200 ms

### Requirement: Which Heroes fly is decided once, on both targets

`HeroFlights` SHALL be written once in C# and transpiled into the runtime, and SHALL decide the flights of a commit from
its departures and arrivals, by these rules, on Photon and in the browser alike:
- a tag with a departure and no arrival, or an arrival and no departure, SHALL NOT fly, and the arriving Hero SHALL
  be drawn in place at once;
- a tag shown by two Heroes that have a box on one side of the commit SHALL NOT fly, and SHALL be said through
  `DevelopmentNotices`; a Hero whose box is empty SHALL NOT be counted;
- a Hero in a layer that is closed SHALL NOT be counted, though a browser keeps a closed layer's elements on the page:
  the layer opening SHALL be the Hero's arrival and the layer closing its departure, and while a closing layer still
  shows its Hero, that Hero SHALL be drawn transparent for as long as the flight lasts;
- a matched Hero inside another matched Hero SHALL NOT fly on its own, and SHALL be drawn in its outer Hero's picture;
- a Hero whose position stays through the commit SHALL NOT fly, wherever its box moves;
- a commit that takes away the arriving Hero of a flight in progress and shows another Hero of the same tag SHALL start
  the next flight from the box the shuttle is at, and when none arrives, SHALL end the flight at once.

#### Scenario: A tag on one side only

- **WHEN** a build replaces a screen holding `Hero("photo-7", …)` with one holding `Hero("photo-8", …)`
- **THEN** no shuttle is drawn, and the arriving Hero is drawn in place on the first frame

#### Scenario: A tag shown twice on one side

- **WHEN** a commit shows two Heroes tagged "photo-7" with a box each, and takes away one Hero tagged "photo-7"
- **THEN** nothing flies, both are drawn in place, and one development notice is heard, naming "photo-7"

#### Scenario: The arm the browser hides is not counted

- **WHEN** the browser shows a screen inside both arms of an `AdaptiveNode`, so that `Hero("photo-7", …)` is in the
  document twice and the arm that does not fit has no box, and a navigation arrives from a page holding "photo-7"
- **THEN** the shuttle flies to the Hero of the arm that is shown, and no notice is heard

#### Scenario: A Hero in a closed layer

- **WHEN** a page keeps a closed `Overlay` holding `Hero("photo-7", …)`, and shows `Hero("photo-7", …)` outside it
- **THEN** a build that moves the one outside flies it, and no notice is heard
- **WHEN** a build opens the layer and takes the one outside away, and a later build does the opposite
- **THEN** the picture flies into the layer, then out of it, and is drawn once in every frame

#### Scenario: Nested Heroes

- **WHEN** a commit takes away `Hero("card-7", Column(Hero("photo-7", …), …))` and shows `Hero("card-7", …)` holding
  `Hero("photo-7", …)` elsewhere
- **THEN** one shuttle flies, the card's, with the photo inside it
- **WHEN** the arriving side shows `Hero("photo-7", …)` and no "card-7"
- **THEN** the photo's shuttle flies on its own

#### Scenario: A Hero that stays does not fly

- **WHEN** a build grows a text above a `Hero("photo-7", …)` whose position stays, moving its box down by 20 points
- **THEN** nothing flies, and the Hero is drawn at its new box on that frame

#### Scenario: A flight diverted

- **WHEN** a 200 ms flight to the detail is at 100 ms and a build goes back, taking the detail's Hero away and showing
  the list's `Hero("photo-7", …)` again
- **THEN** the next flight starts from the box drawn at 100 ms and ends at the list item's box, with no frame drawing
  the shuttle at the detail's box or at the item's box before its end

#### Scenario: A screen that is built for its room

- **WHEN** a build takes away a list holding `Hero("photo-7", …)` and shows a `LayoutBuilder` that answers
  `Hero("photo-7", …)`
- **THEN** the picture flies from the list's box to the box the builder's Hero has, on Photon and in the browser

#### Scenario: Two trees drawn in one frame

- **WHEN** an `AnimatedBuilder` takes away one `Hero("photo-7", …)` and shows another on a frame that draws a second
  `AnimatedBuilder` of the page too
- **THEN** the picture flies from the box the first Hero had

#### Scenario: The same rules on both sides

- **WHEN** the conformance suite hands `HeroFlights` each of the commits above, in .NET and in the browser
- **THEN** both sides answer the same flights, the same notices and the same in-flight boxes at the same times

### Requirement: A flight draws above the app and takes nothing from the page

During a flight, the arriving Hero SHALL keep its box, its semantics and its input, and SHALL draw nothing at its
place unless its `placeholder` stands there. The default shuttle SHALL be the arriving Hero's drawing taken when the
flight starts, scaled uniformly to cover the in-flight box, centred and clipped to it. That drawing SHALL be the one the page shows: a transform of the Hero's child, or of
what the Hero stands in, SHALL be applied to it once, and it SHALL keep the look its place gave it, that of
a scrolled or collapsed header and that of a control that holds text included. A child that draws no box of its own SHALL be hidden and pictured by what it holds. Where a
target cannot copy what the child runs (a frame, a video), its picture SHALL be the empty room it takes, and SHALL start
nothing. Every shuttle SHALL be drawn above the page and above every overlay layer the page shows, and SHALL take no pointer and be hidden from assistive
technology. A layer that plays its exit SHALL be drawn without the Hero that flies out of it, and a frame whose in-flight
box is empty SHALL draw no shuttle.

#### Scenario: The arriving Hero during the flight

- **WHEN** a flight is at 100 ms
- **THEN** a press inside the arriving Hero's box reaches the arriving Hero's own handlers, a screen reader finds the
  arriving Hero where it stands and no second copy of it, and nothing is drawn at the arriving Hero's box but the page
  behind it

#### Scenario: A wide picture flies into a square

- **WHEN** a picture drawn at 400 × 240 flies to a box of 48 × 48 and its last frame before landing is drawn
- **THEN** the default shuttle is scaled by the same factor on both axes, covers the 48 × 48 box and is clipped to it

#### Scenario: A child drawn at another scale

- **WHEN** the arriving Hero's child is laid out at 400 × 240 under a scale of 0.5, its own or a parent's, and a flight
  to it is drawn on its last frame before landing
- **THEN** the picture is drawn at 200 × 120, as the child is once it has landed

#### Scenario: A field that holds text

- **WHEN** the arriving Hero holds, or stands in, a `Control` whose entry shows text, a box of it states a `Populated`
  border, and a flight to it is drawn
- **THEN** the picture is drawn with that border, as the field at its place is

#### Scenario: A child that draws no box

- **WHEN** the arriving Hero's child is an `InView` around a picture, and a flight to it is at 100 ms
- **THEN** the picture is drawn once, in flight, and not at its place

#### Scenario: A flight out of a panel that fades away

- **WHEN** a build takes away a sheet with an exit motion that holds `Hero("photo-7", …)` and shows `Hero("photo-7", …)`
  on the page, and frames are drawn while the sheet fades
- **THEN** each of them draws the sheet fading without the picture, and the picture once, in flight

#### Scenario: A flight into an open panel

- **WHEN** the arriving Hero is inside an overlay layer the page opened (a sheet, a dialog)
- **THEN** the shuttle is drawn above that layer for the whole flight

### Requirement: Reduce Motion replaces a flight with a fade

With Reduce Motion on, a matched tag SHALL NOT move: no shuttle and no placeholder SHALL be built or drawn, and the
arriving Hero SHALL fade in at its own box over `Motion.ReducedCrossfadeMs`. Reduce Motion turned on during a flight
SHALL take the shuttle away from the next frame, the placeholder SHALL give way to the child, and the arriving Hero
SHALL finish fading in at its own box.

#### Scenario: A flight under Reduce Motion

- **WHEN** Reduce Motion is on and a build replaces the list with a detail whose Hero has a shuttle builder and a
  placeholder builder, and frames are drawn at 0, 60 and 120 ms
- **THEN** neither builder is called, no shuttle is drawn, and the arriving Hero is drawn at its own box at opacity
  0, one half and 1, on Photon and in the browser

#### Scenario: Reduce Motion turned on mid-flight

- **WHEN** a 300 ms flight is at 100 ms and Reduce Motion is turned on before the frame at 110 ms
- **THEN** the frame at 110 ms draws no shuttle, and the arriving Hero's child is drawn at its own box

### Requirement: The flight's motion is a role of the theme

`Motion.Flight` SHALL be the handoff's flight role, `new MotionSpec(Motion.SlowMs, Curve.Standard)`, published as
`motion.roles.flight` in `docs/design/tokens.json` and compared with it by `HandoffTokenPinTests`. `IAppTheme.MotionRoles`
SHALL never be null, and SHALL default to `MotionRoles.Default`, whose `Flight` is `Motion.Flight`. `PhotonTheme` SHALL
answer the handoff's role and `MaterialTheme` SHALL answer Material 3's, `new MotionSpec(500, Curve.Standard)`. A flight
SHALL run on the arriving Hero's `motion` when it is given, else on the flight role of the theme in force where the
arriving Hero stands, on Photon and in the browser, and the browser SHALL receive the theme's
role through the theme bridge.

#### Scenario: The handoff's theme flies in 300 ms

- **WHEN** an app themed with `PhotonTheme` flies a Hero with no `motion`, and frames are drawn at 0, 150 and 300 ms
- **THEN** the shuttle is at the departed box, at the path's box for `Curve.Standard.Ease(0.5)`, and gone at 300 ms,
  where the arriving Hero is drawn in place

#### Scenario: Material's theme flies in 500 ms

- **WHEN** the same app is themed with `MaterialTheme.Instance`, after a hydration in the browser and on Photon
- **THEN** the frame at 300 ms still draws the shuttle, at the path's box for `Curve.Standard.Ease(0.6)`, and the
  flight lands at 500 ms

#### Scenario: A Hero's own motion wins

- **WHEN** an app themed with `MaterialTheme.Instance` flies a Hero whose `motion` is `new MotionSpec(200, Curve.Standard)`
- **THEN** the flight lands at 200 ms

#### Scenario: The handoff publishes the role

- **WHEN** `HandoffTokenPinTests` reads `motion.roles.flight` in `docs/design/tokens.json`
- **THEN** it compares its milliseconds with `Motion.Flight.DurationMs`, and fails naming the role when either side
  changes alone or when the handoff stops publishing it

### Requirement: A flight follows its path

`FlightPath.At` SHALL take `t` as a `double` and narrow it to a single once, where it meets the rect.
`FlightPath.Straight` SHALL answer `Rect.Lerp(begin, end, (float)t)`. `FlightPath.Arc` SHALL answer Flutter's
`MaterialRectArcTween` rule: the diagonal whose direction projects most on the vector between the two boxes' centres
is chosen, each of its two corners moves along its own arc (straight when it moves 2 points or less on either axis), and
the box at `t` is the rectangle the two corners span, computed in double and rounded to single once per number, with
`t = 0` and `t = 1` answering the ends exactly. Both SHALL be written once in C# and answer the same in the browser. A
path that throws SHALL be reported once, and its flight SHALL go on along `FlightPath.Straight` and land.

#### Scenario: The two paths at their middle

- **WHEN** `FlightPath.Straight.At` and `FlightPath.Arc.At` are evaluated from `new Rect(16, 400, 48, 48)` to
  `new Rect(200, 40, 160, 120)` at `t = 0.5`, in .NET and in the browser
- **THEN** `Straight` answers `(108, 220, 104, 84)` and `Arc` answers `(150.07317, 273.0322, 126.425446, 57.84789)` on
  both sides

#### Scenario: A path that throws

- **WHEN** the arriving Hero's path throws on a frame of a 200 ms flight
- **THEN** the failure is heard once, that frame and the ones after it draw the shuttle on the straight path, and the
  arriving Hero is drawn in place at 200 ms, on Photon and in the browser

#### Scenario: A Hero flies on the arc

- **WHEN** the scenario's two boxes are a departed and an arriving Hero with `path: FlightPath.Arc` and
  `motion: new MotionSpec(200, Curve.Standard)`, and the frame at the time where `Curve.Standard` eases to 0.5 is drawn
- **THEN** the shuttle is drawn at `(150.07317, 273.0322, 126.425446, 57.84789)` on Photon and in the browser

### Requirement: A shuttle builder draws the flight

A Hero's `shuttle` builder SHALL be called on every frame of a flight with a `HeroShuttle` holding the eased progress,
the in-flight box's size, and the departed and arriving children as nodes that draw their pictures, and its answer
SHALL be laid out at the in-flight box's size, at the in-flight box, in the page's own window: an `AdaptiveNode` in it
SHALL choose the arm the window's width chooses. The arriving Hero's builder SHALL be used, else the
departed Hero's, else `shuttle => shuttle.To`. Each frame SHALL rebuild the builder's subtree alone, on Photon at layout
and in the browser on the frame ticker, and SHALL build no component of the page.

#### Scenario: What a shuttle builder is handed

- **WHEN** a 200 ms flight on `Curve.Standard` from a 48 × 48 box to a 400 × 240 box has a shuttle builder that records
  what it is handed, and frames are drawn at 0, 100 and 200 ms
- **THEN** it is handed progress 0 and size 48 × 48, then `Curve.Standard.Ease(0.5)` and the lerped size, and it is not
  called at 200 ms, on Photon and in the browser

#### Scenario: A crossfade written by the app

- **WHEN** the builder answers a `Stack` of two filling `Box`es, `From` under `BoxStyle.Opacity = 1 - Progress` and
  `To` under `BoxStyle.Opacity = Progress`
- **THEN** the frame at 0 ms draws the departed Hero's picture alone, and the frame before the landing draws mostly the
  arriving one, both covering the in-flight box

#### Scenario: An adaptive answer

- **WHEN** a window 1280 wide flies a Hero through boxes narrower than 600, and its builder answers an `AdaptiveNode`
- **THEN** every frame draws the arm of a window 1280 wide

#### Scenario: An answer that needs its room

- **WHEN** a shuttle or a placeholder answers a `Canvas`, or a `LayoutBuilder` that answers the departed Hero's picture
- **THEN** the first frame that shows the answer shows the canvas painted, and the picture in the room the builder was
  told, on Photon and in the browser

#### Scenario: The departed Hero's builder when the arriving one has none

- **WHEN** only the departed Hero has a shuttle builder
- **THEN** that builder draws the flight

#### Scenario: A builder that throws

- **WHEN** a shuttle builder throws on one of the flight's frames
- **THEN** the failure is reported, the flight goes on with the arriving Hero's picture and lands, and nothing else on the
  page is lost

### Requirement: A placeholder stands at the arriving Hero's place

A Hero's `placeholder` builder SHALL be called once when a flight to it starts, with a `HeroPlaceholder` holding the
Hero's size and a node that draws its child's picture, and its answer SHALL be drawn at the Hero's place, in the page's
own paint order, laid out at the Hero's box and cut by the boxes that cut the Hero, until the flight lands. The answer SHALL take no pointer and be hidden from
assistive technology. With a builder or without one, the child SHALL stay mounted at its place for the whole flight,
drawn transparent, keeping its state, its semantics and its input. The size handed SHALL be the one the Hero is laid out
at, whatever scales it. A placeholder that cannot be built or drawn SHALL be reported and left out, and the flight SHALL
go on and land.

#### Scenario: A placeholder during the flight

- **WHEN** a Hero of 400 × 240 has `placeholder: p => Box(new BoxStyle { Width = p.Size.Width, Height = p.Size.Height,
  Background = theme.SurfaceSubtle })`, and a flight to it is drawn at 100 and 200 ms of 200
- **THEN** at 100 ms its place shows the subtle box of 400 × 240 and not the child, and at 200 ms the child, on Photon
  and in the browser, and the placeholder builder was called once

#### Scenario: A placeholder that cannot be drawn

- **WHEN** a flight starts to a Hero whose placeholder's answer throws as it is drawn
- **THEN** the failure is reported, the shuttle flies with nothing at the Hero's place, and the arriving Hero is drawn in
  place when it lands

#### Scenario: The child keeps its state under a placeholder

- **WHEN** the arriving Hero's child is a component with state of its own, its Hero has a `placeholder` that does not
  use the child, and the flight starts and lands
- **THEN** the component was mounted once and never told it left, a press at its place during the flight reaches it, and
  a screen reader finds it there

#### Scenario: What the page draws over the Hero stays over the placeholder

- **WHEN** a `Stack` holds the arriving Hero and a button above it, and a flight to the Hero with a `placeholder` is at
  100 ms
- **THEN** the button is drawn over the placeholder

#### Scenario: A placeholder in a box that clips

- **WHEN** the arriving Hero, 480 tall, stands in a `ScrollView` or a `Box` that clips, 100 tall, and a flight to it with
  a `placeholder` is at 100 ms
- **THEN** the placeholder is seen in those 100 alone, on Photon and in the browser

#### Scenario: The page renders during a flight

- **WHEN** the component that holds the arriving Hero and what stands after it sets its state while a placeholder is drawn
- **THEN** the page's own children are the ones the build names, in their order, and the placeholder is still drawn at
  the Hero's place

#### Scenario: No placeholder

- **WHEN** a flight to a Hero with no placeholder builder is at 100 ms
- **THEN** the Hero's child is laid out at its place, drawn at opacity 0, and found by a screen reader there

### Requirement: A rect lerps as .NET computes it

`Rect.Lerp(a, b, t)` SHALL answer `a + (b - a) * t` for each of `X`, `Y`, `Width` and `Height`, each operation rounded to
a single as .NET computes it, and the browser's twin SHALL answer the same value.

#### Scenario: A lerp that rounding tells apart

- **WHEN** `Rect.Lerp(new Rect(656.125f, 0, 0, 0), new Rect(1487.5f, 0, 0, 0), 0.638233662f).X` is evaluated in .NET
  and in the browser
- **THEN** both answer `1186.7366f`, and not `1186.73645f`, which a twin computing in double and rounding once answers
