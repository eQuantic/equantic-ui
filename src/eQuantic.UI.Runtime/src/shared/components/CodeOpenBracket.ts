export class CodeOpenBracket {
    constructor(mark: string = '\u0000', around: CodeOpenBracket | null = null) {
        this._marks = around == null ? String(mark) : around._marks.includes(mark) ? around._marks : (around._marks ?? '') + mark;
        this.around = around;
        this.depth = around == null ? 0 : around.depth + 1 | 0;
        this.mark = mark;
    }

    _marks!: string;
    around!: CodeOpenBracket | null;
    depth!: number;
    mark!: string;

    last(opens: string) {
        if (!this._marks.includes(opens)) return null;
        let bracket: CodeOpenBracket = this;
        while (bracket.mark !== opens) bracket = bracket.around!;
        return bracket;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeOpenBracket';
    }
}

