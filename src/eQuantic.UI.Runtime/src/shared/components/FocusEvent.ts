import { FocusNode } from "./FocusNode";

export class FocusEvent {
    constructor(node: FocusNode, hasFocus: boolean, focusChanged: boolean) {
        this.node = node;
        this.hasFocus = hasFocus;
        this.focusChanged = focusChanged;
    }

    node: FocusNode = null!;
    hasFocus: boolean = false;
    focusChanged: boolean = false;

    toString(): string {
        return 'eQuantic.UI.Primitives.FocusEvent';
    }
}

