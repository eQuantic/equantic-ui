import { $TraversalDirectionValue } from "../runtime-exports";

export class DirectionalStep {
    constructor(position: any, direction: $TraversalDirectionValue) {
        this.direction = 'up';
        this.position = position;
        this.direction = direction;
    }

    position: any = null;
    direction!: $TraversalDirectionValue;

    toString(): string {
        return 'eQuantic.UI.Primitives.DirectionalStep';
    }
}

