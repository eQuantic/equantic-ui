import { Point, Rect } from "@equantic/runtime";

export function EmittedTargetTyped$probe() {
    return new Rect(0, 0, 1, 1).contains(new Point(Math.fround(0.7), Math.fround(0.35)));
}

