import { Curve } from "../runtime-exports";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { CurveEvaluator$bezier } from "./CurveEvaluator$bezier";
import { CurveEvaluator$bezierSlope } from "./CurveEvaluator$bezierSlope";
import { CurveEvaluator$bisectionIterations } from "./CurveEvaluator$bisectionIterations";
import { CurveEvaluator$newtonIterations } from "./CurveEvaluator$newtonIterations";
import { CurveEvaluator$newtonMinSlope } from "./CurveEvaluator$newtonMinSlope";
import { CurveEvaluator$precision } from "./CurveEvaluator$precision";

export function CurveEvaluator$solveForX(curve: Curve, x: number) {
    let s = x;
    for (let i = 0; i < CurveEvaluator$newtonIterations; i = i + 1 | 0) {
        let slope = CurveEvaluator$bezierSlope(s, curve.x1, curve.x2);
        if (Math.abs(slope) < CurveEvaluator$newtonMinSlope) break;
        let error = Math.fround(CurveEvaluator$bezier(s, curve.x1, curve.x2) - x);
        if (Math.abs(error) < CurveEvaluator$precision) return s;
        s = Math.fround(s - Math.fround(error / slope));
    }
    let low = 0;
    let high = 1;
    s = $eq$num$clamp(s, low, high, 'single');
    for (let i = 0; i < CurveEvaluator$bisectionIterations; i = i + 1 | 0) {
        let value = CurveEvaluator$bezier(s, curve.x1, curve.x2);
        if (Math.abs(Math.fround(value - x)) < CurveEvaluator$precision) return s;
        if (value < x) low = s; else high = s;
        s = Math.fround(Math.fround(low + high) / 2);
    }
    return s;
}

