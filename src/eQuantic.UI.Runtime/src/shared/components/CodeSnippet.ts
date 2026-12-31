import { CodeSnippetParser } from "./CodeSnippetParser";
import { CodeSnippetPart } from "./CodeSnippetPart";

export class CodeSnippet {
    constructor(body: string, parts: CodeSnippetPart[]) {
        this.body = body;
        this.parts = parts;
    }

    body: string = null!;
    parts: CodeSnippetPart[] = null!;

    static parse(body: string) {
        return new CodeSnippet(body, new CodeSnippetParser(body).parse());
    }

    toString() {
        return this.body;
    }
}

