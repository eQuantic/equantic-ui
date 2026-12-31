import { $TraversalEdgeBehaviorValue } from "../runtime-exports";
import { FocusNode } from "./FocusNode";

export class FocusScopeNode extends FocusNode {
    constructor() {
        const $$traversalEdgeBehavior: $TraversalEdgeBehaviorValue = 'closedLoop';
        const $$directionalTraversalEdgeBehavior: $TraversalEdgeBehaviorValue = 'stop';
        super();
        this.traversalEdgeBehavior = $$traversalEdgeBehavior;
        this.directionalTraversalEdgeBehavior = $$directionalTraversalEdgeBehavior;
    }

    focusedChild: FocusNode | null = null;
    traversalEdgeBehavior!: $TraversalEdgeBehaviorValue;
    directionalTraversalEdgeBehavior!: $TraversalEdgeBehaviorValue;

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusScopeNode';
    }
}

