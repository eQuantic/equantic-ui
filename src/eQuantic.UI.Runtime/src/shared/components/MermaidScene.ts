import { MermaidArrowhead } from "./MermaidArrowhead";
import { MermaidCurve } from "./MermaidCurve";
import { MermaidLabel } from "./MermaidLabel";
import { MermaidPlacedNode } from "./MermaidPlacedNode";
import { MermaidSegment } from "./MermaidSegment";

export class MermaidScene {
    constructor() {
        this.width = 0;
        this.height = 0;
        this.nodes = [];
        this.segments = [];
        this.curves = [];
        this.arrows = [];
        this.labels = [];
    }

    width!: number;
    height!: number;
    nodes!: MermaidPlacedNode[];
    segments!: MermaidSegment[];
    curves!: MermaidCurve[];
    arrows!: MermaidArrowhead[];
    labels!: MermaidLabel[];

    toString(): string {
        return 'eQuantic.UI.Components.MermaidScene';
    }
}

