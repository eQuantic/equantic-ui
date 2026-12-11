import { SheetReference$digits } from "./SheetReference$digits";

export function SheetReference$readRow(text: string) {
    let row: any;
    const $r = (() => {
        let at = 0;
        return ($o => (at = $o.at, row = $o.row, $o.$))(SheetReference$digits(text, at)) && at === text.length;
    })();
    return { $: $r, row };
}

