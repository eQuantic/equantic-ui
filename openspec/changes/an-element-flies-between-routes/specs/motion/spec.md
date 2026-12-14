## ADDED Requirements

### Requirement: A Hero flies from the box it left to the box it arrives at

A `Hero(tag, child, motion)` SHALL lay out and draw its child where it stands, and SHALL add no box of its own: the
server SHALL render its child alone. When one commit takes away the Hero showing a tag and shows another Hero of the
same tag at another position (a page navigation on the web, a build that switches screens on either target), the
arriving Hero's picture SHALL fly from the departed Hero's last box to the arriving Hero's box, on the arriving Hero's
`motion` (`Motion.Enter` when it is null), on Photon and in the browser. The in-flight box at a frame SHALL be
`Rect.Lerp(departed box, destination box, x)`, where `x` is a `CurveSimulation` from 0 to 1 over the motion, and the
frame at which the simulation is done SHALL draw the arriving Hero in place and no picture.

#### Scenario: A picture flies from a list to its detail

- **WHEN** a screen shows `Hero("photo-7", child)` at the box (16, 100, 48, 48), a build replaces that screen with one
  showing `Hero("photo-7", child, new MotionSpec(200, Curve.Standard))` at (0, 0, 400, 240), and frames are drawn at
  0, 100 and 200 ms after that build
- **THEN** the picture is drawn at (16, 100, 48, 48), at `Rect.Lerp` of the two boxes at `Curve.Standard.Ease(0.5)`,
  and not at all at 200 ms, where the arriving Hero is drawn at (0, 0, 400, 240), on Photon and in the browser

#### Scenario: A page navigation flies its picture in a browser

- **WHEN** the dashboard sample's `/gallery` page, whose items wrap their picture in `Hero($"photo-{id}", …)`, is
  pressed on its seventh item, and the router shows `/gallery/7`, whose header is `Hero("photo-7", …)`
- **THEN** a picture is drawn over the page between the item's box and the header's for the length of the motion,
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
- **THEN** the flight lands at y = 0, and no frame draws the picture past it toward y = 900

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
- a matched Hero inside another matched Hero SHALL NOT fly on its own, and SHALL be drawn in its outer Hero's picture;
- a Hero whose position stays through the commit SHALL NOT fly, wherever its box moves;
- a commit that takes away the arriving Hero of a flight in progress and shows another Hero of the same tag SHALL start
  the next flight from the box the picture is at, and when none arrives, SHALL end the flight at once.

#### Scenario: A tag on one side only

- **WHEN** a build replaces a screen holding `Hero("photo-7", …)` with one holding `Hero("photo-8", …)`
- **THEN** no picture is drawn, and the arriving Hero is drawn in place on the first frame

#### Scenario: A tag shown twice on one side

- **WHEN** a commit shows two Heroes tagged "photo-7" with a box each, and takes away one Hero tagged "photo-7"
- **THEN** nothing flies, both are drawn in place, and one development notice is heard, naming "photo-7"

#### Scenario: The arm the browser hides is not counted

- **WHEN** the browser shows a screen inside both arms of an `AdaptiveNode`, so that `Hero("photo-7", …)` is in the
  document twice and the arm that does not fit has no box, and a navigation arrives from a page holding "photo-7"
- **THEN** the picture flies to the Hero of the arm that is shown, and no notice is heard

#### Scenario: Nested Heroes

- **WHEN** a commit takes away `Hero("card-7", Column(Hero("photo-7", …), …))` and shows `Hero("card-7", …)` holding
  `Hero("photo-7", …)` elsewhere
- **THEN** one picture flies, the card's, with the photo inside it
- **WHEN** the arriving side shows `Hero("photo-7", …)` and no "card-7"
- **THEN** the photo's picture flies on its own

#### Scenario: A Hero that stays does not fly

- **WHEN** a build grows a text above a `Hero("photo-7", …)` whose position stays, moving its box down by 20 points
- **THEN** nothing flies, and the Hero is drawn at its new box on that frame

#### Scenario: A flight diverted

- **WHEN** a 200 ms flight to the detail is at 100 ms and a build goes back, taking the detail's Hero away and showing
  the list's `Hero("photo-7", …)` again
- **THEN** the next flight starts from the box drawn at 100 ms and ends at the list item's box, with no frame drawing
  the picture at the detail's box or at the item's box before its end

#### Scenario: The same rules on both sides

- **WHEN** the conformance suite hands `HeroFlights` each of the commits above, in .NET and in the browser
- **THEN** both sides answer the same flights, the same notices and the same in-flight boxes at the same times

### Requirement: A flight draws above the app and takes nothing from the page

During a flight, the arriving Hero SHALL keep its box, its semantics and its input, and SHALL draw nothing at its
place. The picture SHALL be the arriving Hero's drawing taken when the flight starts, scaled uniformly to cover the
in-flight box, centred and clipped to it, drawn above the page and above every overlay layer the page shows, and it
SHALL take no pointer and be hidden from assistive technology.

#### Scenario: The arriving Hero during the flight

- **WHEN** a flight is at 100 ms
- **THEN** a press inside the arriving Hero's box reaches the arriving Hero's own handlers, a screen reader finds the
  arriving Hero where it stands and no second copy of it, and nothing is drawn at the arriving Hero's box but the page
  behind it

#### Scenario: A wide picture flies into a square

- **WHEN** a picture drawn at 400 × 240 flies to a box of 48 × 48 and its last frame before landing is drawn
- **THEN** the picture is scaled by the same factor on both axes, covers the 48 × 48 box and is clipped to it

#### Scenario: A flight into an open panel

- **WHEN** the arriving Hero is inside an overlay layer the page opened (a sheet, a dialog)
- **THEN** the picture is drawn above that layer for the whole flight

### Requirement: Reduce Motion replaces a flight with a fade

With Reduce Motion on, a matched tag SHALL NOT move: no picture SHALL be drawn, and the arriving Hero SHALL fade in at
its own box over `Motion.ReducedCrossfadeMs`. Reduce Motion turned on during a flight SHALL take the picture away from
the next frame, and the arriving Hero SHALL finish fading in at its own box.

#### Scenario: A flight under Reduce Motion

- **WHEN** Reduce Motion is on and a build replaces the list with the detail, and frames are drawn at 0, 60 and 120 ms
- **THEN** no picture is drawn, and the arriving Hero is drawn at its own box at opacity 0, one half and 1, on Photon and
  in the browser

#### Scenario: Reduce Motion turned on mid-flight

- **WHEN** a 300 ms flight is at 100 ms and Reduce Motion is turned on before the frame at 110 ms
- **THEN** the frame at 110 ms draws no picture, and the arriving Hero is drawn at its own box

### Requirement: A rect lerps as .NET computes it

`Rect.Lerp(a, b, t)` SHALL answer `a + (b - a) * t` for each of `X`, `Y`, `Width` and `Height`, each operation rounded to
a single as .NET computes it, and the browser's twin SHALL answer the same value.

#### Scenario: A lerp that rounding tells apart

- **WHEN** `Rect.Lerp(new Rect(656.125f, 0, 0, 0), new Rect(1487.5f, 0, 0, 0), 0.638233662f).X` is evaluated in .NET
  and in the browser
- **THEN** both answer `1186.7366f`, and not `1186.73645f`, which a twin computing in double and rounding once answers
