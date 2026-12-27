import { count as $eq$collections$count } from "../../utils/collections";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { trim as $eq$text$trim } from "../../utils/white-space";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGoToView$lists } from "./CodeGoToView$lists";
import { SdkStrings } from "./SdkStrings";

export function CodeGoToView$saying(editor: CodeEditorController) {
    let goTo = editor.goTo;
    if (goTo.mode === 'line') {
        let line: any; 
        if (!((line = goTo.line) != null)) return SdkStrings.goToLinePrompt(editor.document.lineCount);
        let column: any; 
        if ((column = line.column) != null) return SdkStrings.goToPosition(line.line, column);
        return line.columnStarted ? SdkStrings.goToColumnPrompt(line.line, line.columns) : SdkStrings.goToLineOrColumn(line.line);
    }
    if (goTo.mode === 'symbol') {
        if ($eq$collections$count(editor.symbols.providers) === 0) return SdkStrings.noSymbolProvider;
        if (goTo.isAsking) return SdkStrings.readingSymbols;
        return $eq$text$trim($eq$text$substring(goTo.query, 1)).length === 0 ? SdkStrings.noSymbols : SdkStrings.noMatchingSymbols;
    }
    if (CodeGoToView$lists(goTo.mode)) return SdkStrings.noMatchingPlaces;
    return SdkStrings.goToStart;
}

