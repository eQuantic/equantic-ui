import { $NavigableMoveValue, $NavigableRoleValue, Navigable, VisualNode } from "../runtime-exports";

export function UI$navigable(onMove: (navigableMove: $NavigableMoveValue) => void, rows: VisualNode[], label: string = '', role: $NavigableRoleValue = 'grid', hasHeaderRow: boolean = false, activeCell: [number, number] | null = null, key: string | null = null) {
    return new Navigable(onMove, rows, { label: label, role: role, hasHeaderRow: hasHeaderRow, activeCell: activeCell, key: key });
}

