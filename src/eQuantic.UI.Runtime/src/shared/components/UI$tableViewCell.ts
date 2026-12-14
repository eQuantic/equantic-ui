import { $TableCellRoleValue, VisualNode } from "../runtime-exports";
import { TableViewCell } from "../table-nodes";

export function UI$tableViewCell(row: number, column: number, child: VisualNode, mark: boolean = false, rows: number = 1, columns: number = 1, role: $TableCellRoleValue = 'cell', selected: boolean = false, current: boolean = false) {
    return new TableViewCell(row, column, child, mark, { rows: rows, columns: columns, role: role, selected: selected, current: current });
}

