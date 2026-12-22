import { EmittedFramed } from "./EmittedFramed";
import { EmittedShape } from "./EmittedShape";

export function EmittedShapes$framed(shape: EmittedShape) {
    return (shape as EmittedFramed).child;
}

