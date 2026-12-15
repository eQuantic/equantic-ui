import { $AnimationRepeatValue, MotionSpec, VisualNode } from "../runtime-exports";
import { AnimatedBuilder } from "../animated-builder-node";

export function UI$animatedBuilder(value: number, builder: (value: number) => VisualNode, motion: MotionSpec | null = null, from: number | null = null, repeat: $AnimationRepeatValue = 'none', onEnd: (() => void) | null = null) {
    return new AnimatedBuilder(value, builder, motion, from, repeat, onEnd);
}

