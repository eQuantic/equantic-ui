export function SheetKeymap$isUndoChord(key: string, modifiers: number) {
    return (modifiers & 4) !== 0 && (((key === 'z' || key === 'Z') || key === 'y') || key === 'Y');
}

