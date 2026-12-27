import { $ScrollAlignmentValue } from "../runtime-exports";
import { BuildOwner } from "./BuildOwner";
import { RevealRequest } from "./RevealRequest";

export class GlobalKey {
    constructor(label: string | null = null) {
        this.label = null;
        this.asked = null;
        this.owners = [];
        this.label = label;
    }

    label!: string | null;
    asked!: RevealRequest | null;
    static _asks: number = 0;
    owners!: BuildOwner[];

    ensureVisible(vertical: $ScrollAlignmentValue = 'nearest', horizontal: $ScrollAlignmentValue = 'nearest', animated: boolean = true) {
        this.asked = new RevealRequest(this, vertical, horizontal, animated, ++GlobalKey._asks);
        for (const owner of this.owners) owner.askReveal(this);
    }

    toString() {
        let label: any; 
        return (($0) => (($0 != null && $0.length > 0) && (label = $0, true)))(this.label) ? `GlobalKey(${label})` : 'GlobalKey';
    }
}

