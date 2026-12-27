# app-layout Delta

## MODIFIED Requirements

### Requirement: A layout reads the location it shows

`Navigator.Of(context).Location` SHALL answer the path of the page being shown as the app writes it,
with no query and no language segment: the request's path on the server, and in the browser the path of
the page on screen, which a navigation changes as the next page is drawn, before the layout builds around
it. A layout that builds while the next page loads SHALL read the path of the page it still shows.

#### Scenario: A page under a language segment

- **WHEN** an app declares `UseCultureRoutes("en", "pt-BR")` and the page at `/charts` is served at
  `/pt-BR/charts`
- **THEN** `Navigator.Of(context).Location` answers `/charts` on the server and in the browser

#### Scenario: The active destination follows the page

- **WHEN** a layout marks the sidebar entry whose href equals `Navigator.Of(context).Location`, and the
  reader navigates from `/charts` to `/table`
- **THEN** the server's markup for `/charts` and the browser after the navigation each mark the entry
  of the page shown

#### Scenario: A layout that builds while the next page loads

- **WHEN** the reader follows a link from `/charts` to `/table`, whose data has not come, and the layout
  builds again
- **THEN** it still marks the entry of `/charts`
