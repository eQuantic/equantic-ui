import { EmittedRow } from "./EmittedRow";
import { EmittedShape } from "./EmittedShape";

export function EmittedShapes$count(shape: EmittedShape) {
    return (shape as EmittedRow).children.length;
}

