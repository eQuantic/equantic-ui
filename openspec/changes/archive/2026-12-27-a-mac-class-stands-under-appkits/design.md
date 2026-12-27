# Design

## Prior art

Read on 2026-12-27.

- **Flutter** writes its view in Objective-C (`@implementation FlutterView`, `FlutterView.mm`), so the compiler states the
  parent and the linker loads AppKit: neither case below exists there.
- **.NET MAUI** stands on .NET for macOS, whose registrar makes each class at run time as this shell does
  (`Registrar.cs`, `DynamicRegistrar.cs`): it registers the parent first, takes its lock before it makes the pair, and
  keeps the class in its table after `objc_registerClassPair`.
- **Apple** documents the superclass of `objc_allocateClassPair` as "`Nil` to create a new root class", and nil as its
  answer when the class could not be made, the name taken being the example it gives.

This shell does what the registrar does, for its two classes: the parent first, one maker, the class handed out last.

## Decisions

### D1. The parent is asked through `AppKit.Class`, and its absence throws

`AppKit.Class` already loads the framework before it looks, and `PhotonAccessibility` used it for that reason (#338). The
view did not. One door, `AppKit.Subclass`, does both and refuses nil, so a third class can't meet it again.

### D2. `Lazy<IntPtr>` holds each class

Its default mode runs the factory once and hands every other thread the finished value. A field written before
`objc_registerClassPair` handed a class that was not registered yet, and a lock around each member would say the same with
more to read. The factory that throws is remembered: a process whose AppKit has no `NSView` has no second chance.

## Proof

A program of its own (`MacClassesHost`), since a class is made once in a process and AppKit stays loaded in it: eight
threads ask at the same moment for both classes, with nothing loaded, and each says what the classes answer and that each
is the one its name finds, which a class not registered yet is not, nor one of two that two threads made. It has 30
seconds, and the test fails when it does not end.
