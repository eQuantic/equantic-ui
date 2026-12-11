import { SortableTheme, SortPlacement$copyElevation, SortPlacement$copyOpacity, SortPlacement$liftedOpacity, SortPlacement$opacity, SortPlacement$tiltMax } from "../runtime-exports";

export function SortPlacement$look(theme: SortableTheme | null, own: SortableTheme | null) {
    let look = SortableTheme.merge(theme, own);
    return new SortableTheme({ liftedOpacity: SortPlacement$opacity(look?.liftedOpacity ?? Math.fround(SortPlacement$liftedOpacity)), copyOpacity: SortPlacement$opacity(look?.copyOpacity ?? Math.fround(SortPlacement$copyOpacity)), copyElevation: look?.copyElevation ?? SortPlacement$copyElevation, maxLean: look?.maxLean ?? SortPlacement$tiltMax });
}

