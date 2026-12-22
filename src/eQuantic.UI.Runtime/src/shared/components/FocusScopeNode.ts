import { $TraversalEdgeBehaviorValue } from "../runtime-exports";
import { FocusNode } from "./FocusNode";

export class FocusScopeNode extends FocusNode {
    constructor() {
        const $$traversalEdgeBehavior: $TraversalEdgeBehaviorValue = 'closedLoop';
        const $$directionalTraversalEdgeBehavior: $TraversalEdgeBehaviorValue = 'stop';
        super();
        this.focusedChild = null;
        this.traversalEdgeBehavior = $$traversalEdgeBehavior;
        this.directionalTraversalEdgeBehavior = $$directionalTraversalEdgeBehavior;
    }

    focusedChild!: FocusNode | null;
    traversalEdgeBehavior!: $TraversalEdgeBehaviorValue;
    directionalTraversalEdgeBehavior!: $TraversalEdgeBehaviorValue;

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusScopeNode';
    }
}

