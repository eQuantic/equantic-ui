import { $eq, $TableCellRoleValue, MotionSpec, VisualNode } from "../runtime-exports";
import { TableViewCell } from "../table-nodes";

export function UI$tableViewCell(row: number, column: number, child: VisualNode, mark: boolean = false, rows: number = 1, columns: number = 1, role: $TableCellRoleValue = 'cell', selected: boolean = false, current: boolean = false, glide: MotionSpec | null = null, key: string | null = null) {
    return new TableViewCell(row, column, child, mark, rows, columns, role, selected, current, glide, { key: key ?? (mark ? null : $eq.text.format(row, null, undefined, undefined, 'int32') + ':' + $eq.text.format(column, null, undefined, undefined, 'int32')) });
}

