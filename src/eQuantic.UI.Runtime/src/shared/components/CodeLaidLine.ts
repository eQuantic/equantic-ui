import { CodeToken } from "./CodeToken";

export class CodeLaidLine {
    constructor(grammar: CodeToken[] = null!, names: CodeToken[] = null!, brackets: CodeToken[] = null!, tokens: CodeToken[] = null!) {
        this.grammar = grammar;
        this.names = names;
        this.brackets = brackets;
        this.tokens = tokens;
    }

    grammar!: CodeToken[];
    names!: CodeToken[];
    brackets!: CodeToken[];
    tokens!: CodeToken[];

    isOf(fromGrammar: CodeToken[], fromNames: CodeToken[], fromBrackets: CodeToken[]) {
        return this.grammar === fromGrammar && this.names === fromNames && this.brackets === fromBrackets;
    }

    toString(): string {
        return 'eQuantic.UI.Code.CodeLaidLine';
    }
}

