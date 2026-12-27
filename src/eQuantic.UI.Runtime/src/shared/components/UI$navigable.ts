import { $NavigableMoveValue, $NavigableRoleValue, Navigable, VisualNode } from "../runtime-exports";

export function UI$navigable(onMove: (navigableMove: $NavigableMoveValue) => void, rows: VisualNode[], label: string = '', role: $NavigableRoleValue = 'grid', hasHeaderRow: boolean = false, activeCell: [number, number] | null = null, onTextSearch: ((string: string) => void) | null = null, key: string | null = null) {
    return new Navigable(onMove, rows, label, role, hasHeaderRow, activeCell, onTextSearch, { key: key });
}

