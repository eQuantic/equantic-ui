import { $TableCellRoleValue, MotionSpec, VisualNode } from "../runtime-exports";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { TableViewCell } from "../table-nodes";

export function UI$tableViewCell(row: number, column: number, child: VisualNode, mark: boolean = false, rows: number = 1, columns: number = 1, role: $TableCellRoleValue = 'cell', selected: boolean = false, current: boolean = false, glide: MotionSpec | null = null, key: string | null = null) {
    return new TableViewCell(row, column, child, mark, rows, columns, role, selected, current, glide, { key: key ?? (mark ? null : $eq$text$plain(row, 'int32') + ':' + $eq$text$plain(column, 'int32')) });
}

