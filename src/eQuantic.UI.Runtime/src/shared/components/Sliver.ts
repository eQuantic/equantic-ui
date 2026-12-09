import { SliverConstraints, SliverContext, SliverGeometry, VisualNode } from "../runtime-exports";

export abstract class Sliver {
    constructor() {}

    abstract layout(constraints: SliverConstraints, context: SliverContext): SliverGeometry;
    abstract build(constraints: SliverConstraints, context: SliverContext): VisualNode;

    toString(): string {
        return 'eQuantic.UI.Components.Sliver';
    }
}

