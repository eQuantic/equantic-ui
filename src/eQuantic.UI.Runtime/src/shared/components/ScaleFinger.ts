import { Point } from "../runtime-exports";

export class ScaleFinger {
    constructor(pointer: number, at: Point) {
        this.pointer = 0;
        this.at = new Point();
        this.from = new Point();
        this.counts = false;
        this.pointer = pointer;
        this.at = at;
        this.from = at;
    }

    pointer!: number;
    at!: Point;
    from!: Point;
    counts!: boolean;

    toString(): string {
        return 'eQuantic.UI.Primitives.ScaleFinger';
    }
}

