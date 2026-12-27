import { $eq } from "@equantic/runtime";
import { EmittedShape } from "./EmittedShape";
import { EmittedSquare } from "./EmittedSquare";

export function EmittedShapes$sideOf(shape: EmittedShape) {
    return ($eq.castTo(shape, ($x: any) => $x instanceof EmittedSquare, 'eQuantic.UI.Web.Tests.Fixtures.EmittedSquare') as EmittedSquare).side;
}

