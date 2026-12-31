import { EdgeInsets, Grid, GridTrack, SizeValue, Space, VisualNode } from "../runtime-exports";

export function UI$grid(columns: GridTrack[], gap: Space = new Space(), rowGap: Space | null = null, width?: SizeValue, height?: SizeValue, padding: EdgeInsets | null = null, key: string | null = null, children: VisualNode[] | null = null) {
    let node = new Grid(columns, gap, rowGap, width, height, padding, { key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

