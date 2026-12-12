import { Curve } from "../runtime-exports";
import { CurveEvaluator$bezierSlope } from "./CurveEvaluator$bezierSlope";
import { CurveEvaluator$newtonMinSlope } from "./CurveEvaluator$newtonMinSlope";
import { CurveEvaluator$slopeStep } from "./CurveEvaluator$slopeStep";
import { CurveEvaluator$solveForX } from "./CurveEvaluator$solveForX";

export function CurveEvaluator$slope(curve: Curve, t: number) {
    if (t < 0 || t > 1) return 0;
    if (curve.x1 === curve.y1 && curve.x2 === curve.y2) return 1;
    let s = CurveEvaluator$solveForX(curve, t);
    let run = CurveEvaluator$bezierSlope(s, curve.x1, curve.x2);
    if (Math.abs(run) < CurveEvaluator$newtonMinSlope) {
        s = s < 0.5 ? Math.fround(s + CurveEvaluator$slopeStep) : Math.fround(s - CurveEvaluator$slopeStep);
        run = CurveEvaluator$bezierSlope(s, curve.x1, curve.x2);
    }
    return Math.fround(CurveEvaluator$bezierSlope(s, curve.y1, curve.y2) / run);
}

