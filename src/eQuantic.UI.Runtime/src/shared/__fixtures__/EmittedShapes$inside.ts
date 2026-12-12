import { EmittedCard } from "./EmittedCard";
import { EmittedShape } from "./EmittedShape";

export function EmittedShapes$inside(shape: EmittedShape) {
    return (shape as EmittedCard).child;
}

