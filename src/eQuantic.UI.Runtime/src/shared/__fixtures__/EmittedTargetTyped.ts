import { Point, Text, TextRun } from "@equantic/runtime";

export class EmittedTargetTyped {
    static across(from: Point) {
        return from.x;
    }

    static probe() {
        return EmittedTargetTyped.across(new Point(Math.fround(0.7), Math.fround(0.35)));
    }

    static spans() {
        return new Text('x', null, null, null, null, false, false, null, 0, { spans: [new TextRun('a'), new TextRun('b', null, true)] });
    }
}

