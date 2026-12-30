import { VisualNode } from "../runtime-exports";
import { Memo } from "./Memo";

export function UI$memo(value: any, builder: () => VisualNode, key: string | null = null) {
    return new Memo(value, builder, { key: key });
}

