import { $FocusRequestKindValue, $TraversalDirectionValue } from "../runtime-exports";
import { DirectionalStep } from "./DirectionalStep";
import { FocusNode } from "./FocusNode";

export class FocusRequest {
    constructor(kind: $FocusRequestKindValue, node: FocusNode, ticket: number, chained: boolean = false, from: any = null, direction: $TraversalDirectionValue = 'up', steps: DirectionalStep[] | null = null) {
        this.kind = 'focus';
        this.direction = 'up';
        this.kind = kind;
        this.node = node;
        this.ticket = ticket;
        this.chained = chained;
        this.from = from;
        this.direction = direction;
        this.steps = steps;
    }

    kind!: $FocusRequestKindValue;
    node: FocusNode = null!;
    ticket: number = 0;
    chained: boolean = false;
    from: any = null;
    direction!: $TraversalDirectionValue;
    steps: DirectionalStep[] | null = null;

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusRequest';
    }
}

