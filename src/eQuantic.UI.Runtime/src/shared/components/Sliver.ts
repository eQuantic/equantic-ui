import { VisualNode } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverGeometry } from "./SliverGeometry";

export abstract class Sliver {
    constructor() {}

    abstract layout(constraints: SliverConstraints): SliverGeometry;
    abstract build(constraints: SliverConstraints): VisualNode;

    toString(): string {
        return 'eQuantic.UI.Components.Sliver';
    }
}

