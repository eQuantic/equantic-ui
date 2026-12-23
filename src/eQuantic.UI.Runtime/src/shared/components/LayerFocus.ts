import { FocusScopeNode } from "./FocusScopeNode";

export class LayerFocus {
    constructor(scope: FocusScopeNode) {
        this.scope = null!;
        this.recorded = false;
        this.placed = false;
        this.opener = null;
        this.place = -1;
        this.beneath = null;
        this.start = null;
        this.scope = scope;
    }

    scope!: FocusScopeNode;
    recorded!: boolean;
    placed!: boolean;
    opener!: any;
    place!: number;
    beneath!: FocusScopeNode | null;
    start!: any;

    takeOver(closed: LayerFocus) {
        this.opener = closed.opener;
        this.place = closed.place;
        this.beneath = closed.beneath;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.LayerFocus';
    }
}

