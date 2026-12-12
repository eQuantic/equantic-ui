import { $KeyboardConventionValue } from "../runtime-exports";

export function SheetKeymap$isCycleAnchor(key: string, modifiers: number, convention: $KeyboardConventionValue) {
    return key === 'F4' && modifiers === 0 || convention === 'apple' && modifiers === 4 && (key === 't' || key === 'T');
}

