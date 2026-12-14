import { $KeyboardConventionValue } from "../runtime-exports";

export function SheetKeymap$isDateOrTime(key: string, modifiers: number, convention: $KeyboardConventionValue) {
    let time: any;
    const $r = (() => {
        time = false;
        if (!((key === ';' || key === ':'))) return false;
        if (convention === 'apple') {
            if (modifiers === 8) return true;
            time = true;
            return modifiers === 4;
        }
        if (modifiers === 4) return true;
        time = true;
        return modifiers === (4 | 1);
    })();
    return { $: $r, time };
}

