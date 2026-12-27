import { OpacityGradient, OpacityMask, VisualNode } from "../runtime-exports";

export function UI$opacityMask(gradient: OpacityGradient, child: VisualNode, key: string | null = null) {
    return new OpacityMask(gradient, child, { key: key });
}

