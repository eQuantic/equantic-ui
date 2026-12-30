import { Control, VisualNode } from "../runtime-exports";

export function UI$control(child: VisualNode, disabled: boolean = false, populated: boolean | null = null, key: string | null = null) {
    return new Control(child, disabled, populated, { key: key });
}

