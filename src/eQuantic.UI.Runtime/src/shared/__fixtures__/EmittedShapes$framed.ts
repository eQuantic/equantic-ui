import { $eq } from "@equantic/runtime";
import { EmittedFramed } from "./EmittedFramed";
import { EmittedShape } from "./EmittedShape";

export function EmittedShapes$framed(shape: EmittedShape) {
    return ($eq.castTo(shape, ($x: any) => $x instanceof EmittedFramed, 'eQuantic.UI.Web.Tests.Fixtures.EmittedFramed') as EmittedFramed).child;
}

