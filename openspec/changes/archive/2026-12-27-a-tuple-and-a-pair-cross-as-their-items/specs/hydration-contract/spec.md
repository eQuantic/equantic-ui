## ADDED Requirements

### Requirement: A tuple and a pair cross as the array of their items

A value tuple SHALL cross the wire, both ways, as the array of its items in their order, each written and read as a value of its own type,
the ones past the seventh in the same array. A `KeyValuePair` SHALL cross as the array of its key and its value, and SHALL reach the browser's
code as the pair a dictionary yields, which answers to `Key` and `Value` and takes apart in two. A member an item's twin computes SHALL stay
out of the item where the browser rebuilds every item, as it does in a list.
A value held as `object` says no type, so the browser SHALL read a tuple or a pair in it as the array it crossed as, as it reads any other
value held so as its JSON.

#### Scenario: What a prefetch filled

- **WHEN** a page's prefetch fills a `(long, Article?)`, a tuple of nine items, a list of tuples, a `KeyValuePair<string, long>`, a dictionary
  keyed by a tuple and a record that holds one of each, and its `Build` reads and computes with their items
- **THEN** the browser's first build draws what the server drew, where the tuples arrived with no item and the pairs with no key

#### Scenario: A tuple with an item the browser reads as JSON

- **WHEN** a `(Row, object)` crosses, where `Row` computes a total
- **THEN** both items cross whole, the total included
