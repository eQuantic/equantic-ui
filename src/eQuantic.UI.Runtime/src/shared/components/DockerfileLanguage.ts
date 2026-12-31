import { $eq } from "../runtime-exports";
import { CodeLanguageRules } from "./CodeLanguageRules";
import { CodeLanguages } from "./CodeLanguages";
import { CodeLineScan$pastSpace } from "./CodeLineScan$pastSpace";
import { CodeState } from "./CodeState";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$add } from "./CodeTokenLayer$add";

export class DockerfileLanguage {
    static $interfaces = ['eQuantic.UI.Code.ICodeLanguage'];

    constructor() {
        this.rules = (() => { let $n0: CodeLanguageRules; return ($n0 = new CodeLanguageRules(), $n0.lineComment = '#', $n0.indentAfter = $eq.held(['\\'], '<>z__ReadOnlySingleElementList`1[System.Char]'), $n0.outdentOn = $eq.held([], 'System.Char[]'), $n0); })();
        this.keywords = ['ADD', 'ARG', 'AS', 'CMD', 'COPY', 'ENTRYPOINT', 'ENV', 'EXPOSE', 'FROM', 'HEALTHCHECK', 'LABEL', 'MAINTAINER', 'NONE', 'ONBUILD', 'RUN', 'SHELL', 'STOPSIGNAL', 'USER', 'VOLUME', 'WORKDIR'];
    }

    rules!: CodeLanguageRules;
    keywords!: string[];
    static stateContinued: number = 1;

    get name(): string {
        return 'Dockerfile';
    }

    tokenize(line: string, state: CodeState, into: CodeToken[]) {
        let i = DockerfileLanguage.pastSpace(line, 0);
        let held: any; 
        if ((held = state.inside) != null) {
            let inner = state.inner ?? CodeState.start;
            let between = $eq.equals(inner, CodeState.start) || inner.value === 5;
            if (between && (i === line.length || line[i] === '#')) {
                CodeTokenLayer$add(into, i, line.length - i | 0, 'comment');
                return state;
            }
            return DockerfileLanguage.rest(line, 0, held, inner, into);
        }
        if (i === line.length) return CodeState.start;
        if (line[i] === '#') {
            CodeTokenLayer$add(into, i, line.length - i | 0, 'comment');
            return CodeState.start;
        }
        let end = DockerfileLanguage.wordEnd(line, i);
        let word = $eq.text.toUpper(line.slice(i, end), true);
        if (!this.keywords.includes(word)) return DockerfileLanguage.rest(line, i, CodeLanguages.shell, CodeState.fromInt(5), into);
        CodeTokenLayer$add(into, i, end - i | 0, 'keyword');
        let next = DockerfileLanguage.pastSpace(line, end);
        if (word === 'ONBUILD' && next < line.length) {
            end = DockerfileLanguage.wordEnd(line, next);
            word = $eq.text.toUpper(line.slice(next, end), true);
            CodeTokenLayer$add(into, next, end - next | 0, 'keyword');
            next = DockerfileLanguage.pastSpace(line, end);
        }
        let command: any; 
        if (word === 'HEALTHCHECK' && (($0) => (($0 >= 0 && true) && (command = $0, true)))(DockerfileLanguage.commandAt(line, next))) {
            DockerfileLanguage.rest(line.slice(0, command), next, CodeLanguages.shell, CodeState.fromInt(5), into);
            end = DockerfileLanguage.wordEnd(line, command);
            word = line.slice(command, end);
            CodeTokenLayer$add(into, command, end - command | 0, 'keyword');
            next = DockerfileLanguage.pastSpace(line, end);
        }
        let first: any; 
        if (next < line.length && line[next] === '[' && (true && (first = DockerfileLanguage.pastSpace(line, next + 1 | 0), true)) && (first === line.length || (($0) => ($0 === '"' || $0 === ']'))(line[first]))) return DockerfileLanguage.rest(line, next, CodeLanguages.json, CodeState.start, into);
        let from = into.length;
        let runs = ((word === 'RUN' || word === 'CMD') || word === 'ENTRYPOINT');
        let after = DockerfileLanguage.rest(line, next, CodeLanguages.shell, runs ? CodeState.start : CodeState.fromInt(5), into);
        for (let at = from + 1 | 0; word === 'FROM' && at < into.length; at = at + 1 | 0) if (into[at].length === 2 && $eq.text.toUpper(line.slice(into[at].start, into[at].end), true) === 'AS') $eq.collections.listSet(into, at, $eq.withPatch(into[at], { kind: 'keyword' }));
        return after;
    }

    opensBlock(before: string) {
        return $eq.text.trimEnd(before).endsWith('\\') && !$eq.text.isWhiteSpace(before[0]);
    }

    static rest(line: string, start: number, held: any, inner: CodeState, into: CodeToken[]) {
        let tokens: CodeToken[] = [];
        let after = held.tokenize(start === 0 ? line : line.slice(start), inner, tokens);
        for (const token of $eq.collections.listWalk(tokens)) $eq.collections.listAdd(into, $eq.withPatch(token, { start: token.start + start | 0 }));
        let $n1: CodeState; 
        return after.value !== 0 || line.endsWith('\\') ? ($n1 = new CodeState(DockerfileLanguage.stateContinued), $n1.inside = held, $n1.inner = after, $n1) : CodeState.start;
    }

    static commandAt(line: string, from: number) {
        for (let i = from; i < line.length; i = DockerfileLanguage.pastSpace(line, DockerfileLanguage.wordEnd(line, i))) if ($eq.text.toUpper(line.slice(i, DockerfileLanguage.wordEnd(line, i)), true) === 'CMD') return i;
        return -1;
    }

    static wordEnd(line: string, index: number) {
        let end = index;
        while (end < line.length && !$eq.text.isWhiteSpace(line[end])) end = end + 1 | 0;
        return end;
    }

    static pastSpace(line: string, index: number) {
        return CodeLineScan$pastSpace(line, index);
    }

    get folds(): any {
        return null;
    }

    closesBlock(after: string) {
        return after.length > 0 && this.rules.outdentOn.includes(after[0]);
    }

    endsBlock(_before: string) {
        return false;
    }

    continues(_before: string) {
        return '';
    }

    toString(): string {
        return 'eQuantic.UI.Code.DockerfileLanguage';
    }
}

