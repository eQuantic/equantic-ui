import { $TraversalDirectionValue } from "../runtime-exports";

export class DirectionalStep {
    constructor(position: any, direction: $TraversalDirectionValue) {
        this.position = null;
        this.direction = 'up';
        this.position = position;
        this.direction = direction;
    }

    position!: any;
    direction!: $TraversalDirectionValue;

    toString(): string {
        return 'eQuantic.UI.Primitives.DirectionalStep';
    }
}

