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
alone. A disabled pressable between the two does not run, and the one around it does. A run of text that links is part of a
sentence, and is followed alone even where it is all the sentence says.

### In a browser, the first control the click reaches takes it

A click bubbles from where it lands. Each element's listener asks `takesThePress`, which knows the control the same click
pressed last: none yet, and the element takes it unless a field, a link or a panel stands between the click and it. One
already, and the element runs only when it lent itself to that one. Nothing is stopped: what an app writes with the escape
hatch hears every click, as the DOM sends it.

*Considered:* `stopPropagation` in the control that took the press. A person's analytics, the click that closes a menu and an
app's own element around the card would have stopped hearing clicks that nothing else says happened.

*Considered:* asking the element at the point, in one listener on the document. Each component's click is a listener of its
own element, which hydration puts there, and a listener on the document would have had to keep a second list of them.

### A link is followed by the browser, so a control in one says no

A browser follows the link a click lands in by default, whoever ran before it. A control that takes the press prevents that
default, and so does a field. The app's router listened on the document in the capture phase, before anything in the page
could say so, and it listens as the click comes up now, where it reads the default as any handler does. The guard of a press
that lost still hears the click before both, on the window (#2756).

A click reaches no `disabled` element, and Chromium and Firefox send it to none of the ones around it either: a disabled
button in a link was a hole in the link. A control inside another one takes no pointer while it is disabled, so the pointer
lands on what is around it, which is what the rule says. The pointer's shape is then that one's too, as on Photon.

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
- In a browser a link inside a disabled pressable inside another control takes no pointer, since the disabled one takes none
  and what it holds takes what it takes: the press is the control's around the two. On Photon the link is followed.
- An enabled pressable with nothing to run shows its own pressed look while the one around it runs. It did before.
- A disabled control inside a gesture detector inside a link is one control fewer for the arena: the link is the press there
  too, so a tap on it follows the link.
