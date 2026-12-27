import { CodePosition } from "./CodePosition";

export function CodeNarrowing$at(origin: CodePosition, position: CodePosition) {
    return new CodePosition(origin.line + position.line | 0, position.line === 0 ? origin.column + position.column | 0 : position.column);
}

