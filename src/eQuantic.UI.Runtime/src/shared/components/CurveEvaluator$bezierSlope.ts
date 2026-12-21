export function CurveEvaluator$bezierSlope(s: number, a: number, b: number) {
    let inverse = Math.fround(1 - s);
    return Math.fround(Math.fround(Math.fround(Math.fround(Math.fround(3 * inverse) * inverse) * a) + Math.fround(Math.fround(Math.fround(6 * inverse) * s) * Math.fround(b - a))) + Math.fround(Math.fround(Math.fround(3 * s) * s) * Math.fround(1 - b)));
}

