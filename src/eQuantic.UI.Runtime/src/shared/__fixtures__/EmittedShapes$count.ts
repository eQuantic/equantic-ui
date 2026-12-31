import { $eq } from "@equantic/runtime";
import { EmittedRow } from "./EmittedRow";
import { EmittedShape } from "./EmittedShape";

export function EmittedShapes$count(shape: EmittedShape) {
    return ($eq.castTo(shape, ($x: any) => $x instanceof EmittedRow, 'eQuantic.UI.Web.Tests.Fixtures.EmittedRow') as EmittedRow).children.length;
}

