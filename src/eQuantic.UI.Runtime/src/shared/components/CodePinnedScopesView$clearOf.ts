import { Rect } from "../runtime-exports";

export function CodePinnedScopesView$clearOf(shown: Rect, clearTop: number) {
    let top = Math.max(shown.top, clearTop);
    return new Rect(shown.x, top, shown.width, Math.max(0, Math.fround(shown.bottom - top)));
}

