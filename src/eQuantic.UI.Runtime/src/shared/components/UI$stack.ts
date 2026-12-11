import { $AlignmentValue, SizeValue, Stack, VisualNode } from "../runtime-exports";

export function UI$stack(align: $AlignmentValue = 'topStart', width?: SizeValue, height?: SizeValue, children: VisualNode[] | null = null) {
    let node = new Stack(align, { width: width, height: height });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

