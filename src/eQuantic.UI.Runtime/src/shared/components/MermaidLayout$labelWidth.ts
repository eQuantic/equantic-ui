export function MermaidLayout$labelWidth(label: string, pad: number, min: number, max: number) {
    let w = Math.fround(Math.fround(Math.imul(label.length, 8)) + pad);
    if (w < min) return min;
    if (w > max) return max;
    return w;
}

