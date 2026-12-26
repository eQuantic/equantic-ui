import { SheetDocument } from "./SheetDocument";
import { SheetRange } from "./SheetRange";
import { TsvCodec$written } from "./TsvCodec$written";

export function TsvCodec$serialize(document: SheetDocument, range: SheetRange) {
    return TsvCodec$written(document, range, document.heldIn(range));
}

