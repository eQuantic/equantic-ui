# Design

## When a value is copied (#2686)

C# copies a mutable struct wherever it flows. The twin copies it on write instead (#560), so that a value nobody writes is
never copied. That is right only if the copy is taken after everything that could give the value another name, and before
the write.

**The copy stands where the write is.** `cell.Value = Keep(cell)` is `(($v0) => (cell = cell.$clone(), cell.value = $v0))(keep(cell))`.
An arrow is a cost in the module and at run time, so it is written only where evaluating the value can reach the one being
written: it reads that variable whole, or it runs code of the app and the variable is a field, an element, or a local a
lambda names. `cell.Value = 4` and `cell.Value = other.Count + 1` are written as they were.

**Alternatives.** Copying on every read is what C# does and is always right, and it allocates at every argument and return
of a tuple. Copying around the whole assignment always (the arrow everywhere) is right too and grows every module that
writes a struct, for a case most writes do not have.

## What a `ref` parameter is (#2686)

The caller's variable is the only name that may change. The twin hands an object over, so the caller first gives its variable
a copy of its own (`a = a.$clone()`), and the method writes that object in place: a member directly, and the whole of it
with `Object.assign(c, value)`, as `this = value` already was. Three things follow, and each has a row:

- code that reads the caller's variable while the method runs, a lambda that captured it, sees each write at once;
- the receiver of an extension over `this ref`, which no call hands back, is written too;
- what leaves the method, `var was = c`, an argument, a return, is a copy, as `this` is where it leaves its struct.

The rule is about the variable, so it holds wherever C# hands one over. A step (`c++`) and a compound assignment write the
object too, with the value they answer copied where it is kept. A value's own indexer, `a[0] = 5`, is a method that writes
`a`, so `a` is given its copy once the keys and the value are evaluated. A method over `T` cannot know that `T` is a struct:
its caller does, so it hands over a copy and writes back into its own variable what the method leaves there.

**Where nothing can travel back.** A method with an `out` answers a record of its value and its outs. A JavaScript
constructor answers the object it builds, and a member of an extension block is called as a plain function by every one of
its callers, a property included. A struct needs no way back, since it is written in place. A number does, and it is refused
where it is lost: at the argument for a constructor, which may be called with a variable or with `out _`, and at the member
for a block. Answering a record from a constructor (`new` keeps an object its constructor returns) was the alternative. It
would hand every `new`, every derived class and every reviver another object than the one built.

**Alternative.** Giving the parameter a copy inside the method and handing it back is what an `out` does. It is wrong for the
first two, and it is what a reader would write first, so a row fails for it.

## A call's method in parentheses (#2682)

The strategies are asked with the call as it reads without them. The freed call is made in a copy of the whole tree, so a
strategy that looks at what stands around the call still finds it, and each node of the copy is mapped to the one it stands
for, which is how the model is asked about any node the build rewrote. The alternative, teaching each strategy to look
through the parentheses, touches every strategy that reads a call and leaves the next one to forget it.

## The sections of a `switch` (#2687)

The switch already opened a block for what its sections' expressions declare. The locals more than one section names, and
every local function of a section, are declared there. The block is entered once for each run of the switch, so a lambda in a
loop keeps the variable of its own turn. Hoisting them to the method would share one across the turns. What the switch reads
stands inside the block it opens, so a name the block declares would hide the outer one: `switch (this.kind)` is untouched, and
where the governing expression names one of them it is read into a constant in front of the block.
