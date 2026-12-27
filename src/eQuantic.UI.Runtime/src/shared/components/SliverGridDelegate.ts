import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverGridLayout } from "./SliverGridLayout";

export abstract class SliverGridDelegate {
    constructor() {}

    abstract getLayout(constraints: SliverConstraints, context: SliverContext): SliverGridLayout;

    toString(): string {
        return 'eQuantic.UI.Components.SliverGridDelegate';
    }
}

