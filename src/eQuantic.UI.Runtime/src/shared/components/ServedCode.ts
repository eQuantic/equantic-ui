import { $CodeAskValue, $CodeDefinitionKindValue } from "../runtime-exports";
import { CodeCompletionContext } from "./CodeCompletionContext";
import { CodeCompletionItem } from "./CodeCompletionItem";
import { CodeCompletionList } from "./CodeCompletionList";
import { CodeDocument } from "./CodeDocument";
import { CodeLinesChange } from "./CodeLinesChange";
import { CodePosition } from "./CodePosition";
import { CodeQuestion } from "./CodeQuestion";
import { CodeReply } from "./CodeReply";
import { CodeServes } from "./CodeServes";
import { CodeSignatureContext } from "./CodeSignatureContext";
import { CodeTextAsked } from "./CodeTextAsked";
import { ServedList } from "./ServedList";
import { ServedText } from "./ServedText";
import { cancellationNone as $eq$cancellation$none, CancellationToken } from "../../utils/cancellation";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { removeAt as $eq$collections$listRemoveAt } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { lockGate as $eq$lockGate } from "../../utils/net-object";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class ServedCode {
    static $interfaces = ['eQuantic.UI.Code.ICodeCompletionProvider', 'eQuantic.UI.Code.ICodeDefinitionProvider', 'eQuantic.UI.Code.ICodeFoldProvider', 'eQuantic.UI.Code.ICodeHoverProvider', 'eQuantic.UI.Code.ICodeReferenceProvider', 'eQuantic.UI.Code.ICodeSignatureProvider', 'eQuantic.UI.Code.ICodeSymbolProvider', 'eQuantic.UI.Code.IServedCode'];

    constructor(served: string, path: string, line: any) {
        this._served = null!;
        this._path = null!;
        this._line = null;
        this._editor = crypto.randomUUID();
        this._gate = {};
        this._texts = [];
        this._lists = [];
        this._revision = 0;
        this._listed = 0;
        this._held = 0;
        this._serves = null;
        this._isRefused = false;
        this._isRefusalTold = false;
        this._tooLong = 2147483647;
        this._served = served;
        this._path = path;
        this._line = line;
        this.openAsync();
    }

    _served!: string;
    _path!: string;
    _line!: any;
    _editor!: string;
    _gate!: object;
    _texts!: ServedText[];
    _lists!: ServedList[];
    _revision!: number;
    _listed!: number;
    _held!: number;
    _serves!: CodeServes | null;
    _isRefused!: boolean;
    _isRefusalTold!: boolean;
    _tooLong!: number;
    static kept: number = 8;

    get triggerCharacters(): string[] {
        return this._serves?.completes ?? [];
    }

    get signatureTriggerCharacters(): string[] {
        return this._serves?.signs ?? [];
    }

    get signatureRetriggerCharacters(): string[] {
        return this._serves?.signsAgain ?? [];
    }

    async completeAsync(document: CodeDocument, position: CodePosition, context: CodeCompletionContext, cancellation: CancellationToken) {
        let number = null;
        $eq$lockGate(this._gate);
        number = this._listed = this._listed + 1 | 0;
        let question = $eq$withPatch(this.asking('completion'), { list: number, position: position, trigger: context.trigger, character: context.character, language: context.language.name });
        let listing = ((await this.askAsync(question, document, cancellation))?.list ?? null);
        if (listing == null) return CodeCompletionList.empty;
        let list = listing.whole();
        $eq$lockGate(this._gate);
        {
            $eq$collections$listAdd(this._lists, new ServedList(number, list.items));
            if (this._lists.length > ServedCode.kept) $eq$collections$listRemoveAt(this._lists, 0);
        }
        return list;
    }

    async resolveAsync(item: CodeCompletionItem, cancellation: CancellationToken) {
        let question = this.asking('entry');
        let isListed = false;
        $eq$lockGate(this._gate);
        {
            for (const list of $eq$collections$listWalk(this._lists)) {
                for (let i = 0; i < $eq$collections$count(list.items) && !isListed; i = i + 1 | 0) {
                    if (!($eq$collections$item(list.items, i) === item)) continue;
                    question = $eq$withPatch(question, { list: list.number, entry: i });
                    isListed = true;
                }
            }
        }
        let entry: any; 
        if (isListed && (($0) => (($0 != null && ($0.entry != null)) && (entry = $0.entry, true)))(await this.askAsync(question, null, cancellation))) return entry.whole();
        if (item.writtenOnceResolved) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], `The code server no longer has the list '${item.label}' was in.`);
        return item;
    }

    async hoverAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken) {
        return ((await this.askAsync($eq$withPatch(this.asking('hover'), { position: position }), document, cancellation))?.hover ?? null);
    }

    async signatureHelpAsync(document: CodeDocument, position: CodePosition, context: CodeSignatureContext, cancellation: CancellationToken) {
        return ((await this.askAsync($eq$withPatch(this.asking('signature'), { position: position, signature: context }), document, cancellation))?.signature ?? null);
    }

    async definitionsAsync(document: CodeDocument, position: CodePosition, kind: $CodeDefinitionKindValue, cancellation: CancellationToken) {
        return (await this.askAsync($eq$withPatch(this.asking('definitions'), { position: position, definition: kind }), document, cancellation))?.places ?? [];
    }

    async referencesAsync(document: CodeDocument, position: CodePosition, cancellation: CancellationToken) {
        return (await this.askAsync($eq$withPatch(this.asking('references'), { position: position }), document, cancellation))?.places ?? [];
    }

    async symbolsAsync(document: CodeDocument, cancellation: CancellationToken) {
        return (await this.askAsync(this.asking('symbols'), document, cancellation))?.symbols ?? [];
    }

    async foldsAsync(document: CodeDocument, cancellation: CancellationToken) {
        return (await this.askAsync(this.asking('folds'), document, cancellation))?.folds ?? [];
    }

    asking(ask: $CodeAskValue) {
        return new CodeQuestion(this._served, this._path, this._editor, ask);
    }

    async openAsync() {
        try {
            this.learn(await this._line.askAsync($eq$withPatch(this.asking('opening'), { introduce: true }), $eq$cancellation$none));
        } catch {}
    }

    async askAsync(question: CodeQuestion, document: CodeDocument | null, cancellation: CancellationToken) {
        let serves: any; 
        if ((serves = this._serves) != null && !serves.asks.includes(question.ask)) return null;
        if (this._isRefused) return this.refused();
        if (!(document == null) && document.length >= this._tooLong) return null;
        let text = document == null ? null : this.numbered(document);
        let reply = await this._line.askAsync(this.stated(question, text, this._held), cancellation);
        for (let again = 0; again < 2 && reply.kind === 'lost' && !(text == null); again = again + 1 | 0) reply = await this._line.askAsync(this.stated(question, text, again === 0 ? reply.holds : 0), cancellation);
        this.learn(reply);
        switch (reply.kind) {
            case 'answered':
                if (!(text == null)) this.hold(text.revision);
                return reply;
            case 'refused':
                return this.refused();
            case 'tooLong':
                if (!(document == null)) {
                    $eq$lockGate(this._gate);
                    this._tooLong = Math.min(this._tooLong, document.length);
                }
                throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], `The text is longer than the code server takes. Eq:CodeServer:MaxDocumentLength is its limit.`);
            case 'busy':
                throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'The code server had no room for the question. Eq:CodeServer:MaxConcurrentQuestions and MaxEditors are its limits.');
            default:
                throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'The code server lost the text of the question, told whole.');
        }
    }

    learn(reply: CodeReply) {
        let serves: any; 
        if ((serves = reply.serves) != null) this._serves = serves;
        if (reply.kind === 'refused') this._isRefused = true;
    }

    refused() {
        $eq$lockGate(this._gate);
        {
            if (this._isRefusalTold) return null;
            this._isRefusalTold = true;
        }
        throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], `The app's server serves no code named '${this._served}' to this person. UseCodeServer names what it serves, and its rule says to whom.`);
    }

    numbered(document: CodeDocument) {
        $eq$lockGate(this._gate);
        {
            if (this._texts.length > 0 && (this._texts[this._texts.length - 1 | 0].document === document)) return this._texts[this._texts.length - 1 | 0];
            this._revision = this._revision + 1 | 0;
            let text = new ServedText(this._revision, document);
            $eq$collections$listAdd(this._texts, text);
            for (let i = 0; i < this._texts.length && this._texts.length > ServedCode.kept; i = i + 1 | 0) {
                if (this._texts[i].revision === this._held) continue;
                $eq$collections$listRemoveAt(this._texts, i);
                i = i - 1 | 0;
            }
            return text;
        }
    }

    stated(question: CodeQuestion, text: ServedText | null, held: number) {
        let introduce = this._serves == null;
        if (text == null) return $eq$withPatch(question, { introduce: introduce });
        $eq$lockGate(this._gate);
        {
            let since = 0;
            let from = CodeDocument.empty;
            for (const each of $eq$collections$listWalk(this._texts)) {
                if (each.revision !== held) continue;
                since = each.revision;
                from = each.document;
            }
            let change = since === text.revision ? null : CodeLinesChange.between(from, text.document);
            return $eq$withPatch(question, { introduce: introduce, text: new CodeTextAsked(text.revision, since, change, text.document.lineCount, text.document.length) });
        }
    }

    hold(revision: number) {
        $eq$lockGate(this._gate);
        {
            if (revision > this._held) this._held = revision;
        }
    }

    toString(): string {
        return 'eQuantic.UI.Code.ServedCode';
    }
}

