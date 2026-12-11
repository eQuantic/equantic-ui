import { SortableTheme } from "../runtime-exports";
import { SortPlacement$copyElevation } from "./SortPlacement$copyElevation";
import { SortPlacement$copyOpacity } from "./SortPlacement$copyOpacity";
import { SortPlacement$liftedOpacity } from "./SortPlacement$liftedOpacity";
import { SortPlacement$opacity } from "./SortPlacement$opacity";
import { SortPlacement$tiltMax } from "./SortPlacement$tiltMax";

export function SortPlacement$look(theme: SortableTheme | null, own: SortableTheme | null) {
    let look = SortableTheme.merge(theme, own);
    return new SortableTheme({ liftedOpacity: SortPlacement$opacity(look?.liftedOpacity ?? Math.fround(SortPlacement$liftedOpacity)), copyOpacity: SortPlacement$opacity(look?.copyOpacity ?? Math.fround(SortPlacement$copyOpacity)), copyElevation: look?.copyElevation ?? SortPlacement$copyElevation, maxLean: look?.maxLean ?? SortPlacement$tiltMax });
}

