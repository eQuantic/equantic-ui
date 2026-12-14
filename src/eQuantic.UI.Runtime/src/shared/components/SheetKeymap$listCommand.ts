export function SheetKeymap$listCommand(key: string) {
    return (() => { const $s = key; if ($s === 'ArrowDown') return 'completionNext'; if ($s === 'ArrowUp') return 'completionPrevious'; if ($s === 'PageDown') return 'completionNextPage'; if ($s === 'PageUp') return 'completionPreviousPage'; if ($s === 'Tab') return 'completionAccept'; if ($s === 'Escape') return 'completionHide'; return null; })();
}

