import { FocusNode } from "./FocusNode";
import { FocusScopeNode } from "./FocusScopeNode";

export class LayerFocus {
    constructor(scope: FocusScopeNode) {
        this.scope = scope;
    }

    scope: FocusScopeNode = null!;
    recorded: boolean = false;
    placed: boolean = false;
    onScreen: boolean = false;
    opener: any = null;
    place: number = -1;
    beneath: FocusScopeNode | null = null;
    start: any = null;
    autofocus: FocusNode | null = null;
    entered: boolean = false;

    enter() {
        this.entered = true;
        this.start = null;
        this.autofocus = null;
    }

    takeOver(closed: LayerFocus) {
        this.opener = closed.opener;
        this.place = closed.place;
        this.beneath = closed.beneath;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.LayerFocus';
    }
}

