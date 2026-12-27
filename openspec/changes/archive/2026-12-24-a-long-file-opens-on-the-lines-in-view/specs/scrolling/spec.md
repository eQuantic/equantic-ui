## ADDED Requirements

### Requirement: A scroll view says where it stands as it comes on screen

A `ScrollView` SHALL say through `OnScrolled` where it stands once it is on screen, before anyone scrolls it, on the web and on
Photon: a view a browser puts in a new element, or one its reader scrolled before the page's code came, stands where its
component did not put it, and a component that builds only what is in view builds it there.

#### Scenario: A component moved within its page

- **WHEN** an app moves an editor it keeps, scrolled to line 5,000, to the other side of a preview
- **THEN** its new view stands at the top, `OnScrolled` reports 0, and the lines there are drawn with nobody scrolling

#### Scenario: A reader who scrolled the server's page

- **WHEN** a reader scrolls a view of the page a server wrote to 3,000 before its code arrives
- **THEN** `OnScrolled` reports 3,000

#### Scenario: A view the window does not show

- **WHEN** a view is mounted in an arm the window does not show, and the window then shows it
- **THEN** `OnScrolled` reports nothing until then, and where it stands once it does
