import { MotionSpec, Rect } from "../runtime-exports";
import { throwIfNull as $eq$guard$throwIfNull } from "../../utils/guards";
import { Hero } from "../hero-node";

export class HeroSide {
    constructor(node: Hero, position: any, box: Rect, motion: MotionSpec, within: any[] | null = null) {
        this.node = null!;
        this.position = null;
        this.box = new Rect();
        this.motion = undefined!;
        this.within = null!;
        $eq$guard$throwIfNull(node, 'node');
        $eq$guard$throwIfNull(position, 'position');
        this.node = node;
        this.position = position;
        this.box = box;
        this.motion = motion;
        this.within = within ?? [];
    }

    node!: Hero;
    position!: any;
    box!: Rect;
    motion!: MotionSpec;
    within!: any[];

    toString(): string {
        return 'eQuantic.UI.Primitives.HeroSide';
    }
}

