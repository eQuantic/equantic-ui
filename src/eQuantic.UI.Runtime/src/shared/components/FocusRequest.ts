import { $FocusRequestKindValue, $TraversalDirectionValue } from "../runtime-exports";
import { DirectionalStep } from "./DirectionalStep";
import { FocusNode } from "./FocusNode";

export class FocusRequest {
    constructor(kind: $FocusRequestKindValue, node: FocusNode, ticket: number, chained: boolean = false, from: any = null, direction: $TraversalDirectionValue = 'up', steps: DirectionalStep[] | null = null) {
        this.kind = 'focus';
        this.node = null!;
        this.ticket = 0;
        this.chained = false;
        this.from = null;
        this.direction = 'up';
        this.steps = null;
        this.kind = kind;
        this.node = node;
        this.ticket = ticket;
        this.chained = chained;
        this.from = from;
        this.direction = direction;
        this.steps = steps;
    }

    kind!: $FocusRequestKindValue;
    node!: FocusNode;
    ticket!: number;
    chained!: boolean;
    from!: any;
    direction!: $TraversalDirectionValue;
    steps!: DirectionalStep[] | null;

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusRequest';
    }
}

