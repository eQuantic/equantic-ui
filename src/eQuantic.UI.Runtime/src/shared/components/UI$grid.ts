import { $CrossAlignValue, Grid, GridTrack, SizeValue, VisualNode } from "../runtime-exports";

export function UI$grid(columns: GridTrack[], gap: number = 0, rowGap: number | null = null, cross: $CrossAlignValue = 'stretch', width?: SizeValue, height?: SizeValue, key: string | null = null, children: VisualNode[] | null = null) {
    let node = new Grid(columns, gap, rowGap, cross, { width: width, height: height, key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

