import { describe, expect, it } from 'vitest';
import { componentName, configurationName } from './component-identity';

/** A class as the served set holds one: its own name is a letter, and its identity is what eqc wrote (#3065). */
const served = (identity?: string) => {
  const f = class {};
  Object.defineProperty(f, 'name', { value: 'f' });
  return new (Object.assign(f, identity === undefined ? {} : { $typeId: identity }))();
};

describe("a message names a component's class as C# does", () => {
  it.each([
    ['eQuantic.UI.Components.Accordion', 'Accordion'],
    ['App.Pages.Board+Row', 'Row'],
    ['App.Picker`1', 'Picker'],
    ['Loose', 'Loose'],
  ])('%s is %s', (identity, name) => {
    expect(componentName(served(identity))).toBe(name);
    expect(configurationName(Object.assign(served(identity), { nodeKind: 'component' }))).toBe(name);
  });

  it('falls back to the name of a class that carries no identity', () => {
    class Written {}
    expect(componentName(new Written())).toBe('Written');
  });

  it("names a node by its kind, which is NodeKind's member", () => {
    expect(configurationName(Object.assign(served(), { nodeKind: 'animatedBuilder' }))).toBe('AnimatedBuilder');
  });
});
