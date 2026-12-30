## Prior art

**Flutter** (`services/autofill.dart`, `widgets/autofill.dart`, the engine's `TextInputPlugin.java`, `FlutterTextInputPlugin.mm` and
`autofill_hint.dart`). `TextField(autofillHints: const [AutofillHints.name])`: a list of strings, of about eighty constants, each
documented with the platforms that know it. The list is empty by default, which leaves Android's service to guess, and null
turns autofill off. Fields that are filled together stand in an `AutofillGroup`, and the group's end commits what was typed, so
it may be saved. Each engine translates the string: an `autocomplete` on the web, a `UITextContentType` on iOS, a virtual view
structure on Android, where the focused field has its real bounds and the others of the group are said to be one pixel wide. On
iOS the plugin makes a hidden `UITextField` for each field of a group with a password, which is how one touch fills a name and
its password and how iOS saves them.
What it costs the person who writes it: the keyboard and the hint are said apart for every field, an e-mail field with no hint
is offered nothing on iOS, a hint misspelled is a string nobody checks, and a sign-in without the group fills one field.

**Blazor** (`Web/src/Forms/InputText.cs`). Nothing of its own: the attribute is passed through, `autocomplete="given-name"`.

**.NET MAUI** (`Core/src/Platform/iOS/KeyboardExtensions.cs`, `TextFieldExtensions.cs`). No API. A keyboard of `Date` or `Time` sets a
content type on iOS and no other does. On Android each control is a native view, which the service reads by itself.

**What we take and what we do differently.** Flutter's: the field names it, each target translates, and leaving the screen
commits. An enum and not a string, so a wrong one does not compile and a member with no word on a target stops our build. One,
and not a list: a list is there to try a second name where a platform does not know the first, which is the translation's
work, and Android is told both of its names where it has two. And no group: the frame knows its fields, so every one that asks
is told of, each with its own bounds, and a sign-in is filled at one touch with nothing written around it.

## Goals / Non-Goals

**Goals:** a field asks for what it is to be filled with, on the web, on an iPhone and on Android, and a kind's own autofill is
offered on Android too.

**Non-Goals:** a name and its password filled at one touch on an iPhone, and saved there: UIKit sees the one view the keyboard
types into, and offers for that one. It takes a view of its own for each field, which is #3302. The parts of a birthday and of a
card's expiry in fields of their own: a value is added when a form asks for it. `Autofill` on `MoneyInput`, `NumberInput`,
`MaskedInput` and the pickers: none of what is saved is an amount, and a masked field is the first to ask for one when it does.

## Decisions

### What a field asks for is one value of the node

`TextEntry.Autofill` holds what the field was given, or what its kind implies, and null when neither says. The node works it out
where it is made, once, so no realizer has the rule: the web had it in its table of kinds, the session of the phones had it again,
and Android would have been the third. A kind implies nothing in a field that hides what is typed, or in one of several lines.
`None` is a value and null is none: a field that refuses says `autocomplete="off"`, and one that says nothing leaves the browser
to its own guess, as it is today.
Alternative: a bool that turns autofill off beside the enum. Rejected: two parameters that can contradict each other.

### The names are the person's, not HTML's

`City`, `Region`, `Country`, `CurrentPassword`. HTML's `address-level2` is a city in most countries and says so nowhere, and Flutter has
both `addressCity` and `streetAddressLevel2`, one for each platform's word. The set is what the four targets share and a form
asks for, and it is append-only as every enum of the vocabulary is.

### Android sees every field of the screen that asks

The window has one view, so the service saw nothing in it. The view answers `OnProvideAutofillVirtualStructure` with a virtual child
for each field of the frame that asks, by the id its position keeps, with its name, its text, its bounds and its hints, and
takes what the person chose in `Autofill`. It tells the manager when the caret enters such a field and leaves it, when one it told
of changes, since the service saves a copy, and it commits when all of them have left the screen.
What is said and when is `AutofillSession`, beside `TextInputSession` and for its reason: it reads the host and names no platform,
so every suite runs it. The shell only translates.
A field that asks for nothing is not told of. Android's own rule for a native field is the other one: tell of all and let the
service guess. A guess puts a saved password in a field nobody meant for one, and the person who writes the field has the word
to say it now.
A field that hides what is typed is told of with its value, marked as sensitive, as a native password field is: it is what the
service saves.
Alternative: only the field being edited, as Flutter with no group. Rejected: a sign-in would be filled in two touches, for want
of something the frame already knows.

A form is over when none of its fields is DRAWN, not when none may be filled: a page that disables its fields while it sends
them, and one a dialog covers, are still there, and a commit at that moment would offer to save a password nobody has
accepted. What a modal layer covers is not told of nor filled, since the person could not see it change.

The bounds are told with the field, and the system draws its offer beside them, so a field that the keyboard's rise or a scroll
moved is left and entered again where it rests. Told at each step, the offer would close and open all the way. The shell asks
once more on the first tick that draws nothing, so the rest does not wait for the caret to blink.

### The other fields of the form are filled where they stand

The field being edited takes its value as an edit of the keyboard, so the caret goes after the text and the keyboard is told.
Another field has no caret: its position keeps the text until the page builds it again, and its handler runs once, as a key typed
in it would do. A field with no handler, or one that is disabled, takes nothing.

### A line with no width is asked for as the contract writes it

`ITextMeasurer` says it in its own page: `float.PositiveInfinity` is unconstrained. The realizer asked the rasterizer for
`float.MaxValue` in four places, for the line being edited and for the text before its caret. Core Text and DirectWrite take a float
and drew it whole. Android's `StaticLayout` takes a whole number, and the shell tests for infinity before it makes one, so this one
was cast: an ARM processor answers the largest whole number and an x64 one the smallest, which is no width at all.
Fixed where the contract was broken, so a test that runs everywhere holds it, and the rasterizer's page now says the same words.
Alternative: a cast in the Android shell that saturates. Rejected: the next shell that needs a whole number would meet it again.

## Risks / Trade-offs

- [A form that is gone may have been given up, and the service offers to save it] → Flutter's default and Android's own. The
  service asks the person, who says no.
- [An iPhone knows a card and a birthday from iOS 17 on] → an older one is told nothing for them, a card's number apart, which is
  what it is told today.
- [A browser may ignore `off`] → Chrome fills a sign-in in spite of it. It is what a page can say.
