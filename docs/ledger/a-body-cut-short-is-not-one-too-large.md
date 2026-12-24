- **2026-12-22 · A request body cut short is not answered as one too large**: a Server Action whose body never arrived
  whole was answered 413, and its log said the body had exceeded the limit, for a body of 251 bytes under a limit of
  1 MB. Kestrel throws one exception for all it refuses while a body is read and says which in the status, and the
  endpoint never read it. It is answered 400 now, or 408 when it came too slowly, and the log says that it ended before
  the bytes it announced. The requests that bind and release a topic of a page's events had it the other way round, 400
  for a body past their 8 KB that announced no length, and answer 413
  ([#2731](https://github.com/eQuantic/equantic-ui/issues/2731)).
