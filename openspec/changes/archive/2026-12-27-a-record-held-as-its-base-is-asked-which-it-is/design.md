# Design

## Prior art

Flutter has no server value to rebuild: an object keeps its class in one process. Blazor and MAUI meet the same question where a
value crosses as JSON: `PersistentComponentState` and a server call serialize the declared type, and System.Text.Json writes the
members of the declared type alone unless `[JsonDerivedType]` names the ones below, silently. What we do better is to say so in
the build, only where the page's own code depends on it.

## Decisions

**Refuse, as for a class, rather than send which record it is.** A discriminator on the wire would make every record of a hierarchy
carry its name, change what a Server Action and a prefetch promise of their JSON, and give records a rule classes do not have.
It can come later for both together, and what is refused today would then build.

**One reason, `KeptReason.Derived`, for both.** The state a record keeps to itself is not asked of here: `IsAClassOfTheSource`
still leaves records out, since a record is rebuilt from its own map rather than given what arrived. Only which one it is, is.

**What C# writes counts.** Every record overrides `ToString`, `Equals` and `GetHashCode`, so a text or a comparison of a value held
as a base depends on which it is. A record that
holds one (`record Drawing(Shape Main)`) and a tuple are compared and written by their parts, so those are asked too, and a list one
holds is not: it is compared as the object it is. The overrides are implicit, so an `object` asked for its text (`other.ToString()`) reaches
`object`'s and names no record: following it into each record would refuse pages that never write one.

**A key is not its item.** `_shapes.OrderBy(shape => shape.Name)` compares names. The list of what a call compares held the item for
every such call, which was already wrong for a class, and would have refused most lists of records.
