import { $eq, BoxStyle } from "../runtime-exports";

export function SelectionParts$needsABox(applied: BoxStyle) {
    return !$eq.equals(new BoxStyle({ ...applied, foreground: null, content: null }), new BoxStyle());
}

