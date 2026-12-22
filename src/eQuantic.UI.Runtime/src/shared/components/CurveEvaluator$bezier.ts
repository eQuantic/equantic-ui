export function CurveEvaluator$bezier(s: number, a: number, b: number) {
    let inverse = Math.fround(1 - s);
    return Math.fround(Math.fround(Math.fround(Math.fround(Math.fround(Math.fround(3 * inverse) * inverse) * s) * a) + Math.fround(Math.fround(Math.fround(Math.fround(3 * inverse) * s) * s) * b)) + Math.fround(Math.fround(s * s) * s));
}

