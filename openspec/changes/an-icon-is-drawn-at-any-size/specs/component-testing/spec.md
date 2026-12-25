## MODIFIED Requirements

### Requirement: A served page is hydrated in a test

`HydrationAssert.PageAsync(factory, path)` SHALL serve the app on a port of the machine, load the page at
`path` as a browser loads it, run the page's scripts against the server's markup, and throw a
`HydrationException` whose message names, the most telling first, each thing that went wrong: an error the page
reported, the browser's router choosing another page than the server drew, a page the browser drew over, a
missing string, and each text, attribute or element the browser drew differently from the server. A page that
hydrates as the server drew it SHALL pass. A frame the page draws SHALL have a window at its address with an empty
document, as a browser's frame has before its page loads: nothing SHALL be fetched from that address, and neither
the load it is not given nor what the page posts to it SHALL be reported as the page's error. The frame itself SHALL
be compared as any other element is. The page SHALL be asked for with the cookies `HydrationOptions.Cookies` names,
each redirect on the way SHALL be followed as a browser follows it, sending the cookies held for its address and
keeping each cookie its answer sets, and every request the page makes once it is drawn, its server actions included,
SHALL carry the cookies the browser then holds, a cookie set `HttpOnly` kept from the page's scripts, and a cookie set
`Secure` sent on the loopback as a browser sends it there, one named with the `__Host-` or `__Secure-` prefix too. A cookie name that is not a token, or a value with a character
outside a cookie's octets, bare or between double quotes, SHALL be refused with an
`ArgumentException` before anything is served. It SHALL run under the embedded bun the app was built with, which the
package's build targets find from the app the test project references, so a test project installs nothing
else.

#### Scenario: A page that hydrates as the server drew it

- **WHEN** a test asks for the fixture site's home page, a heading and a counter
- **THEN** the report passes, names `HomePage` as the page the server drew and the router chose, and holds no
  difference

#### Scenario: A label the browser draws blank

- **WHEN** a page's prefetch keeps its title in a static field, which does not cross, and the server draws
  "Our cakes"
- **THEN** the test fails, saying the text was 'Our cakes' on the server and '' in the browser

#### Scenario: An icon size the browser refuses

- **WHEN** a page sets an icon's size to 0 once it is mounted, which happens in the browser alone
- **THEN** the test fails, saying the page reported an error that names "An icon's size is a finite number of dp above zero; got 0"

#### Scenario: A string kept in the first request's language

- **WHEN** a page caches a resource string in a static field on its first build, and the server served the page
  in pt-BR first
- **THEN** a test of the page in English fails, saying the text was 'Olá' on the server and 'Hello' in the
  browser

#### Scenario: A path the router gives another page

- **WHEN** the server rewrites `/promo` to the catalogue, and the route table gives `/promo` to `PromoPage`
- **THEN** the test fails, saying the server drew `CataloguePage` and the browser's router chose `PromoPage` for
  `/promo`

#### Scenario: A page that imports a chunk for its side effects

- **WHEN** a page reaches a component only through another component in a chunk of its own, so its module
  imports the first component's chunk for its side effects alone, as `import"./CataloguePage-….js"`
- **THEN** the chunk is fetched from the server like any other import, and the page hydrates and passes

#### Scenario: A page that draws frames

- **WHEN** a page draws two frames as it hydrates, one framing a page of its own site and one another site, each
  talking through `OnMessage` and posting to its document through `Post`
- **THEN** the page hydrates and passes, the report names no error, and the page of its own site was never asked for

#### Scenario: A frame the browser draws otherwise

- **WHEN** a page's prefetch keeps a frame's address in a static field, which does not cross, so the server frames
  `/framed?drawn=server` and the browser `/framed`
- **THEN** the test fails, saying the attribute src was '/framed?drawn=server' on the server and '/framed' in the
  browser, and names no error

#### Scenario: A page drawn for the cookies the test gives

- **WHEN** a page reads a cookie in its prefetch, draws its word, and once mounted asks a server action which word its
  request carries, and the test gives that cookie in `HydrationOptions.Cookies`
- **THEN** the page hydrates and passes, the report names no error, and the server action heard the word the page was
  drawn with

#### Scenario: A cookie a redirect sets

- **WHEN** the test asks for an address that sets the same cookie `HttpOnly` and redirects to that page
- **THEN** the report stands at the page the redirect led to, which hydrates and passes with no error

#### Scenario: A Secure cookie on the loopback

- **WHEN** the address sets the cookie `Secure` and `HttpOnly`, and the app is served on `127.0.0.1` over plain http
- **THEN** the page and its server action both carry it, and the page hydrates and passes

#### Scenario: A `__Host-` cookie on the loopback

- **WHEN** the address sets the cookie `Secure`, on the root path, under a name with the `__Host-` prefix, and the app is
  served on `127.0.0.1` over plain http
- **THEN** the page and its server action both carry it, and the page hydrates and passes

#### Scenario: A page drawn for a cookie, without it

- **WHEN** the test asks for that page with no cookie
- **THEN** the test fails, saying the page reported "The page was drawn with no cookie."

#### Scenario: A cookie no browser could hold

- **WHEN** the test gives a cookie named `bad;name`, or one whose value is `two words`
- **THEN** `PageAsync` throws an `ArgumentException` naming the cookie, and nothing is served
