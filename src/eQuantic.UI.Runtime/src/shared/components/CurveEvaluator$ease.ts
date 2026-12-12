import { Curve } from "../runtime-exports";
import { CurveEvaluator$bezier } from "./CurveEvaluator$bezier";
import { CurveEvaluator$solveForX } from "./CurveEvaluator$solveForX";

export function CurveEvaluator$ease(curve: Curve, t: number) {
    if (t <= 0) return 0;
    if (t >= 1) return 1;
    if (curve.x1 === curve.y1 && curve.x2 === curve.y2) return t;
    return CurveEvaluator$bezier(CurveEvaluator$solveForX(curve, t), curve.y1, curve.y2);
}

