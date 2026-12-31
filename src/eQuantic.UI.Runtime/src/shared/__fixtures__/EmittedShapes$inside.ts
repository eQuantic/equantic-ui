import { $eq } from "@equantic/runtime";
import { EmittedCard } from "./EmittedCard";
import { EmittedShape } from "./EmittedShape";

export function EmittedShapes$inside(shape: EmittedShape) {
    return ($eq.castTo(shape, ($x: any) => $x instanceof EmittedCard, 'eQuantic.UI.Web.Tests.Fixtures.EmittedCard') as EmittedCard).child;
}

