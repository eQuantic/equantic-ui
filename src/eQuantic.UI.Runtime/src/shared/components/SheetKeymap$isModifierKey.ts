export function SheetKeymap$isModifierKey(key: string) {
    return (((((((((key === 'Shift' || key === 'Control') || key === 'Alt') || key === 'AltGraph') || key === 'Meta') || key === 'OS') || key === 'CapsLock') || key === 'Fn') || key === 'Hyper') || key === 'Super');
}

