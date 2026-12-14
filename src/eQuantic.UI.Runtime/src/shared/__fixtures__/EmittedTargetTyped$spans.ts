import { Text, TextRun } from "@equantic/runtime";

export function EmittedTargetTyped$spans() {
    return new Text('x', null, null, null, null, false, false, null, 0, { spans: [new TextRun('a'), new TextRun('b', null, true)] });
}

