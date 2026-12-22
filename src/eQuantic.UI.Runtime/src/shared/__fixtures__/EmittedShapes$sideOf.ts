import { EmittedShape } from "./EmittedShape";
import { EmittedSquare } from "./EmittedSquare";

export function EmittedShapes$sideOf(shape: EmittedShape) {
    return (shape as EmittedSquare).side;
}

