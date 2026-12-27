import { $FocusRequestKindValue, $TraversalDirectionValue, FocusScopeNode } from "../runtime-exports";
import { FocusManager } from "./FocusManager";
import { FocusRequest } from "./FocusRequest";

export class FocusNode {
    constructor() {
        this.children = [];
    }

    changed: (() => void) | null = null;
    canRequestFocus: boolean = true;
    skipTraversal: boolean = false;
    hasFocus: boolean = false;
    hasPrimaryFocus: boolean = false;
    manager: FocusManager | null = null;
    parent: FocusNode | null = null;
    children!: FocusNode[];
    enclosingScope: FocusScopeNode | null = null;
    frame: number = 0;
    pendingAsk: number = 0;
    onFocusChange: ((bool: boolean) => void) | null = null;
    static _asks: number = 0;

    requestFocus() {
        return this.ask('focus');
    }

    unfocus() {
        let manager: any; 
        if ((manager = this.manager) != null && (manager.holds(this) || manager.requests(this))) this.ask('unfocus');
    }

    nextFocus() {
        let manager: any; 
        return (manager = this.manager) != null && manager.askToMove(this, true);
    }

    previousFocus() {
        let manager: any; 
        return (manager = this.manager) != null && manager.askToMove(this, false);
    }

    focusInDirection(direction: $TraversalDirectionValue) {
        let manager: any; 
        return (manager = this.manager) != null && manager.askInDirection(this, direction);
    }

    raiseChanged() {
        return this.changed?.();
    }

    static nextAsk() {
        FocusNode._asks = FocusNode._asks + 1 | 0;
        return FocusNode._asks;
    }

    ask(kind: $FocusRequestKindValue) {
        let ask = FocusNode.nextAsk();
        let manager: any; 
        if ((manager = this.manager) != null) manager.ask(new FocusRequest(kind, this, ask)); else this.pendingAsk = ask;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusNode';
    }
}

