# Design

## Prior art

- **Flutter** gives a tap to one recognizer. Each `GestureDetector` under the pointer puts its tap recognizer in the arena,
  innermost first, and the first one wins at the release when nothing else asked for the pointer, so an `IconButton` in a
  `ListTile` runs its own press and never the tile's. A detector with no `onTap` creates no tap recognizer
  (`gesture_detector.dart`), so a disabled button leaves the tap to the tile. The look follows the press: an `InkResponse`
  that is pressed tells the one around it, which starts no splash meanwhile (`ink_well.dart`, `handleAnyTapDown` returns when
  `_anyChildInkResponsePressed`).
- **Blazor** walks the element's ancestors as the browser does, and runs every handler until one stops the propagation, which
  the page writes with `@onclick:stopPropagation`. A disabled `button`, `input`, `textarea` or `select` hears no click there
  (`EventDelegator.ts`, `eventIsDisabledOnElement`), and what is around it does.
- **MAUI**'s tap on a view asks the gesture elements inside it at the point first, and leaves its own recognizers out when one
  of them takes it (`TapGestureHandler.OnTap`).

Two of the three give a press to the innermost, and in the third the page has to ask for it. Flutter's answer is the one
taken, with its word on a disabled control. What it does not answer is a link and a field: they are gestures there, and in a
browser they are elements with a default of their own.

## Decisions

### A control is what takes a press of its own

A pressable that is enabled and has something to run, a link with a destination, a field, a code surface, a sheet surface
and an input shape of a drawing. The innermost of them under the pointer takes the press, for the pointer, a tap, a key on
the focused control and a reader's activation alike.

A control that is disabled, or has nothing to run, takes no press, and what is around it does: a pressable, as before, or a
link, which is new. On Photon only what the control stands IN is around it. A press on a disabled button drawn over a link of
something else still dies there, since the button is what the person pointed at.

*Considered:* a disabled control that keeps the press from everything, as a native `<button disabled>` in an `<a>` does. It
would have made a row and a link answer differently to the same button, and would be neither Flutter's answer nor ours of
#1812 and #2321.

### The pair that is one control stays one

A pressable whose content is one control IS that control (#2319): both presses run, the control's first. That is a rule about
one control and not about two, so it stays.

It holds for one link too: a pressable whose only content is a link runs, and the link is followed, whichever way the link
is asked (a press, a tap, Enter, a reader). A `Link` has no callback, so this is how an app closes a menu with the link a
person follows in it, and the documentation site does. The press runs first, since the page the link opens may take the
pressable away. The link lends the pressable no name and no state, as before, and a link beside anything else is followed
alone. A menu's trigger is not all that a pressable around the menu holds, since the panel hangs from it too: the trigger is
pressed alone, with the menu closed as with it open, as on Photon. A disabled pressable between the two does not run, and the one around it does. A run of text that links is part of a
sentence, and is followed alone even where it is all the sentence says.

### In a browser, the first control the click reaches takes it

A click bubbles from where it lands. Each element's listener asks `takesThePress`, and at the first control it reaches the
whole answer is worked out: that control and the ones that lent themselves to it, or nobody, when a field, a link or a panel
stands between the click and it. It is worked out once, since a press may draw the page again before the click reaches the
next element. Nothing is stopped: what an app writes with the escape hatch hears every click, as the DOM sends it.

A key and a reader ask an element, not a point. A pressable whose content is one link is a stop of its own, the first one Tab
reaches. Enter on it makes a click there, as a reader does, and either counts none (`detail` is 0): one listener on the window
turns it into the click on the link, before anything hears it, so the pressable runs as that click reaches it, and the link is
followed. A pressable with nothing to run hears no click and follows its link all the same. The click keeps Shift, which opens
the link in a window of its own. What hangs from the link, a tooltip's words or a menu, is no part of what the pressable holds.

*Considered:* `stopPropagation` in the control that took the press. A person's analytics, the click that closes a menu and an
app's own element around the card would have stopped hearing clicks that nothing else says happened.

*Considered:* asking the element at the point, in one listener on the document. Each component's click is a listener of its
own element, which hydration puts there, and a listener on the document would have had to keep a second list of them.

### A link is followed by the browser, so a control in one says no

A browser follows the link a click lands in by default, whoever ran before it. A control that takes the press prevents that
default. A field, a surface or a panel in a link runs nothing, so one listener on the window prevents it for them, asked at
the click: what a link holds may be drawn again without the link. It is one listener, and not one of each link, since the
server writes a link with none and both sides write the same tree. The app's router listened on the document in the capture phase, before anything in the page
could say so, and it listens as the click comes up now, where it reads the default as any handler does. The guard of a press
that lost still hears the click before both, on the window (#2756). The router notes the link as the click goes down, since a
press may draw another in its place before the click comes up. The middle button's click opens a link too, and is asked the same.

A box a browser ticks and a field that opens a chooser act by that same default, so it is left to them. Chromium then follows no
link around one, and Firefox only for a chooser's, beside opening it: both are a page's own HTML, since no field of the SDK shows
one, and the router follows neither.

A click reaches no `disabled` element, and Chromium and Firefox send it to none of the ones around it either: a disabled
button in a link was a hole in the link. A control inside another one takes no pointer while it is disabled, and neither do
the boxes a `disabled` one draws, which are targets by themselves, so the pointer lands on what is around it, which is what
the rule says. The pointer's shape is then that one's too, on both targets. The host of a tooltip takes the pointer there, or a
disabled button in a row could no longer say why it is off, and the layer of a dialog takes it over the window, or the scrim of
one that no press closes, which is a disabled button, would let a press through to the page. What a dialog's layer holds does
not inherit that: what centres its card stands over the scrim and paints nothing, and would have taken the press that closes
the dialog.

An open panel takes the pointer over its whole box, as Photon's does (#2321). `pointer-events` inherits, and the row a panel
hangs in paints nothing and disclaims it, so a panel that held words and no box let the press through to the page under it.

### On Photon, what is behind a control is nobody

The regions of the page are kept by kind, each kind in the order it is drawn, which does not say which of a link and a pressable
is in front. So each region says its order among all of them, and one question answers for the press, the caret, the pointer's
shape and a tap: the frontmost thing under the point that takes a press. A link or a field in front of a pressable takes the
press from it, whether the pressable is around it, a card, or behind it, the scrim that closes a dialog: a press on a dialog's
link closed the dialog and went nowhere (#2863). One drawn behind the control, a page's field under a sheet's row, has no part.

### The keyboard stays where a pressable says it stays

A press on what stands in a pressable that may not take the keyboard, a menu's item or an option of a completion list, leaves
the keyboard on what has it. That was the browser's answer (#1812), and Photon gave the keyboard to a button in the item. A
field is the exception on both: it is typed into, so it takes the keyboard. In a browser it had not.

### The look follows the press

The pressed look of a pressable was left out while another pressable in it was pressed. It is left out now while anything in
it that takes a press is: a link, a field, a drawing's shape. Photon had it from the press itself.

## What is left

- A code surface and a sheet surface take their press, and the pressable around one still shows its pressed look in a
  browser. Neither is a control with a press to picture, and an editor stands in no card we know of.
- An anchored panel and an overlay stand inside the element that opened them, so a press in one that is open inside a pressable
  shows that pressable's pressed look in a browser, and does not run it. Leaving it out would write the panel into the
  selector of every pressed look.
- An enabled pressable with nothing to run shows its own pressed look while the one around it runs. It did before.
- A disabled control inside a gesture detector inside a link is one control fewer for the arena: the link is the press there
  too, so a tap on it follows the link.
