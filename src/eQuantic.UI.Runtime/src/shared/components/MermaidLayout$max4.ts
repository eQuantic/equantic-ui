export function MermaidLayout$max4(a: number, b: number, c: number, d: number) {
    let m = a > b ? a : b;
    if (c > m) m = c;
    return d > m ? d : m;
}

