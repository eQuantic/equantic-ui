import { PanelPlacement$inset } from "./PanelPlacement$inset";

export function PanelPlacement$down(top: number, bottom: number, above: boolean, gap: number, extent: number, window: number): [number, number] {
    let over = Math.fround(Math.fround(top - gap) - PanelPlacement$inset);
    let under = Math.fround(Math.fround(Math.fround(window - PanelPlacement$inset) - bottom) - gap);
    let named = above ? over : under;
    let other = above ? under : over;
    let stays = extent <= named || extent > other && named >= other;
    let goesOver = stays ? above : !above;
    let room = goesOver ? over : under;
    let height = extent;
    if (extent > room) {
        let seen = Math.fround(Math.min(bottom, window) - Math.max(top, 0));
        if (room < seen) {
            let whole = Math.max(0, Math.min(extent, Math.fround(window - Math.fround(2 * PanelPlacement$inset))));
            return [above ? PanelPlacement$inset : Math.fround(Math.fround(window - PanelPlacement$inset) - whole), whole];
        }
        height = room;
    }
    return [goesOver ? Math.fround(Math.fround(top - gap) - height) : Math.fround(bottom + gap), height];
}

