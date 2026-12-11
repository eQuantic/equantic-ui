import { CellRef } from "../runtime-exports";

export function SheetReference$inside(cell: CellRef, rows: number, cols: number) {
    return cell.row < rows && cell.col < cols;
}

