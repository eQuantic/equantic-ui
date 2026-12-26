# Tasks

## 1. The token

- [x] 1.1 The server hands an action the request's token and reads none from the arguments
- [x] 1.2 The stub leaves the token out and hands it to the bridge, beside the timeout
- [x] 1.3 The bridge ends the request with it and throws .NET's exception
- [x] 1.4 An action whose request is gone is logged as a detail
- [x] 1.5 So is one that ends while it is authorized
- [x] 1.6 A request that ran out of the time the app gives it is ASP.NET Core's to answer

## 2. The defaults

- [x] 2.1 The stub keeps each parameter's default, a partial action's from its definition
- [x] 2.2 The server gives an argument the request lacks its default, and refuses the request where it has none

## 3. Proof

- [x] 3.1 Tests of the stub, the bridge and the endpoint, each failing without its part of the change
- [x] 3.2 The hydration site's `/customer-search`, in a browser over Kestrel: the next key stops the search on the server

## 4. Documentation

- [x] 4.1 The wiki's "Where Your Code Runs", in its five languages
- [x] 4.2 One entry under `docs/ledger/`
