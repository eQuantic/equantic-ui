import { $CrossAlignValue, $MainAlignValue, Column, EdgeInsets, SizeValue, VisualNode } from "../runtime-exports";

export function UI$column(gap: number = 0, main: $MainAlignValue = 'start', cross: $CrossAlignValue = 'stretch', wrap: boolean = false, runGap: number | null = null, padding: EdgeInsets | null = null, width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), key: string | null = null, children: VisualNode[] | null = null) {
    let node = new Column(gap, main, cross, wrap, runGap, padding, { width: width, height: height, key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

