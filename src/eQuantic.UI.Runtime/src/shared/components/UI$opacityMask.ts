import { OpacityGradient, OpacityMask, VisualNode } from "../runtime-exports";

export function UI$opacityMask(gradient: OpacityGradient, child: VisualNode) {
    return new OpacityMask(gradient, child);
}

