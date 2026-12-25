import { $AlignmentValue, SizeValue, Stack, VisualNode } from "../runtime-exports";

export function UI$stack(align: $AlignmentValue = 'topStart', width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), key: string | null = null, children: VisualNode[] | null = null) {
    let node = new Stack(align, { width: width, height: height, key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

