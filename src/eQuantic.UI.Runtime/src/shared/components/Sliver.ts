import { VisualNode } from "../runtime-exports";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGeometry } from "./SliverGeometry";

export abstract class Sliver {
    constructor() {}

    get placeKey(): string | null {
        return null;
    }

    abstract layout(constraints: SliverConstraints, context: SliverContext): SliverGeometry;
    abstract build(constraints: SliverConstraints, context: SliverContext): VisualNode;

    toString(): string {
        return 'eQuantic.UI.Components.Sliver';
    }
}

