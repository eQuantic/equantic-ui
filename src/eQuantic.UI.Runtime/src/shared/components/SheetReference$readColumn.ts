import { SheetReference$letters } from "./SheetReference$letters";

export function SheetReference$readColumn(text: string) {
    let col: any;
    const $r = (() => {
        let at = 0;
        return ($o => (at = $o.at, col = $o.col, $o.$))(SheetReference$letters(text, at)) && at === text.length;
    })();
    return { $: $r, col };
}

