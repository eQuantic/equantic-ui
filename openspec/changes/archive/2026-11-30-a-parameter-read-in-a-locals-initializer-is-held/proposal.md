## Why

Closes #2033, a sub-issue of #1587.

A class's primary-constructor parameter read only inside a method's local initializers (`var width = total / columns;`) was not held by its twin. eqc decides which parameters each instance holds by the members that read them outside an initializer, since a field's or a property's initializer runs in the constructor and reads the constructor's parameter. It skipped every initializer under a member, a local's included, so a parameter read only there was taken for the constructor's alone: the twin never stored it, the method read `this.columns` as `undefined`, and #1556's masonry sample computed every width as `NaN` in the browser while .NET laid the grid out.

## What Changes

- Only a property's own initializer is skipped when eqc reads which parameters a class's members hold; a field's is skipped as a member already. A local's initializer, a lambda's body and a loop inside a method read the parameter as the method runs, and the parameter is held.
- Nothing an app writes changes; a class whose parameter is read only by its property and field initializers still keeps it out of the instance.

Parts reached: eqc (`TypeDeclarationExtensions.HoldsParameter`). Neither the public surface nor the developer surface moves. Nothing breaks.

## Principles

- 4, written once, realized per target: the same class lays out the same grid on the server, on Photon and in the browser.
