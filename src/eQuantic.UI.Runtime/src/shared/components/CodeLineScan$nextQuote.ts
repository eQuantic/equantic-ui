export function CodeLineScan$nextQuote(line: string, from: number, quote: string) {
    for (let i = from; i < line.length; i = i + 1 | 0) {
        if (line[i] === quote) return i;
        if (line[i] === '\\' && quote === '"') i = i + 1 | 0;
    }
    return line.length;
}

