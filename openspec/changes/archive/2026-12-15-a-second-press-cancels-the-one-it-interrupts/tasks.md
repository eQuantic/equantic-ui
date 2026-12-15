# Tasks

## 1. The fix

- [x] 1.1 `HearDown` cancels the followed press where it was last before the new press is heard

## 2. Held

- [x] 2.1 `ListenerHostTests`: a second press on another listener, on the same listener, and outside every listener, each
      with no up between, cancels the followed press first; each fails with main's `HearDown`
