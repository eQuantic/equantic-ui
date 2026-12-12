import { $FocusRequestKindValue } from "../runtime-exports";
import { FocusNode } from "./FocusNode";

export class FocusRequest {
    constructor(kind: $FocusRequestKindValue, node: FocusNode, ticket: number, chained: boolean = false, from: any = null) {
        this.kind = 'focus';
        this.node = null!;
        this.ticket = 0;
        this.chained = false;
        this.from = null;
        this.kind = kind;
        this.node = node;
        this.ticket = ticket;
        this.chained = chained;
        this.from = from;
    }

    kind!: $FocusRequestKindValue;
    node!: FocusNode;
    ticket!: number;
    chained!: boolean;
    from!: any;

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusRequest';
    }
}

