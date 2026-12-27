/**
 * FOR SPECS: the keyboard of a model no page draws (#1900), the C# suites' `TestKeyboard`. A focus manager over the nodes a
 * spec names, each a stop of its own, moved from one to another as the driver moves it: a node tells its model through the
 * manager alone, so a spec that called the model by hand would prove a path nothing takes.
 * Nothing in the runtime imports it, so no bundle carries it.
 */
import { FocusAttachment } from './components/FocusAttachment';
import { FocusManager } from './components/FocusManager';
import type { FocusNode } from './components/FocusNode';
import { TraversalStop } from './components/TraversalStop';
import { Rect } from './value-types';

export class TestKeyboard {
  private readonly manager = new FocusManager(false, () => new Rect(0, 0, 0, 0));

  /** A keyboard over `nodes`, held by none of them yet. */
  constructor(...nodes: FocusNode[]) {
    this.manager.attach(
      nodes.map((node) => new TraversalStop(node, [new FocusAttachment(node, null, false)], true)),
      null,
    );
  }

  /** A keyboard held by `node` already, that `others` may ask for. */
  static on(node: FocusNode, ...others: FocusNode[]): TestKeyboard {
    const keyboard = new TestKeyboard(node, ...others);
    keyboard.manager.focused(node);
    return keyboard;
  }

  /** The node that asked for the keyboard since this was last read, or null when none did. */
  askedFor(): FocusNode | null {
    return (this.manager.takeRequest()?.to as FocusNode | null | undefined) ?? null;
  }
}
