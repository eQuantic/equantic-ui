import { typesOf } from './exceptions';

/** The .NET type a call throws, the most derived, or undefined where it throws nothing. */
export function thrownType(run: () => unknown): string | undefined {
  try {
    run();
  } catch (error) {
    return typesOf(error)?.[0];
  }
  return undefined;
}
