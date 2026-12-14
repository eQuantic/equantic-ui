import { $KeyboardConventionValue } from "../runtime-exports";

export function SheetKeymap$isGoTo(key: string, modifiers: number, convention: $KeyboardConventionValue) {
    return key === 'F5' && modifiers === 0 || (key === 'g' || key === 'G') && modifiers === (convention === 'apple' ? 8 : 4);
}

