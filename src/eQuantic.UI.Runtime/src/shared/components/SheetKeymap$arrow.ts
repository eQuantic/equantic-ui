export function SheetKeymap$arrow(key: string): [number, number] {
    return (() => { const $s = key; if ($s === 'ArrowUp') return [-1, 0]; if ($s === 'ArrowDown') return [1, 0]; if ($s === 'ArrowLeft') return [0, -1]; if ($s === 'ArrowRight') return [0, 1]; return [0, 0]; })();
}

