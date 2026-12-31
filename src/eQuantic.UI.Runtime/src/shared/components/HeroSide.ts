import { $eq, MotionSpec, Rect } from "../runtime-exports";
import { Hero } from "../hero-node";

export class HeroSide {
    constructor(node: Hero, position: any, box: Rect, motion: MotionSpec, within: any[] | null = null) {
        this.box = new Rect();
        this.motion = undefined!;
        $eq.guard.throwIfNull(node, 'node');
        $eq.guard.throwIfNull(position, 'position');
        this.node = node;
        this.position = position;
        this.box = box;
        this.motion = motion;
        this.within = within ?? [];
    }

    node: Hero = null!;
    position: any = null;
    box!: Rect;
    motion!: MotionSpec;
    within: any[] = null!;

    toString(): string {
        return 'eQuantic.UI.Primitives.HeroSide';
    }
}

