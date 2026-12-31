/**
 * What an `await` of a type of the app's waits for (#3294). C# asks the awaiter the type answers whether it is complete, hands it the
 * rest of the method when it is not, and reads its result when it runs again. JavaScript awaits a promise, so this is one
 * that ends when the awaiter calls back, with what its `GetResult` answers or throws.
 *
 * The rest of the method runs on a microtask after the awaiter calls back, where C# runs it inside the call.
 *
 * @param awaiter what the type's `GetAwaiter` answered
 * @param isCompleted the name the awaiter holds `IsCompleted` under
 * @param onCompleted the name it holds the method it is handed the rest through under
 * @param getResult the name it holds `GetResult` under
 */
export function awaited(awaiter: unknown, isCompleted = 'isCompleted', onCompleted = 'onCompleted', getResult = 'getResult'): unknown {
  const asked = awaiter as Record<string, unknown> & Record<string, (then?: () => void) => unknown>;
  if (asked[isCompleted]) return asked[getResult]();
  return new Promise((resolve, reject) => {
    asked[onCompleted](() => {
      try {
        resolve(asked[getResult]());
      } catch (error) {
        reject(error);
      }
    });
  });
}
