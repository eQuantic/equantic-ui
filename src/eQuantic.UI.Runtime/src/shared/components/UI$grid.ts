import { Grid, GridTrack, SizeValue, VisualNode } from "../runtime-exports";

export function UI$grid(columns: GridTrack[], gap: number = 0, rowGap: number | null = null, width?: SizeValue, height?: SizeValue, children: VisualNode[] | null = null) {
    let node = new Grid(columns, gap, rowGap, { width: width, height: height });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

