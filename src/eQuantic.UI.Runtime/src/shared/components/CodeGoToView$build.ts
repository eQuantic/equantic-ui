import { $eq, Anchored, Box, BoxStyle, BuildContext, CornerRadii, EdgeInsets, SizeValue, TextEntry } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGoToView$list } from "./CodeGoToView$list";
import { CodeGoToView$lists } from "./CodeGoToView$lists";
import { CodeGoToView$said } from "./CodeGoToView$said";
import { CodeGoToView$saying } from "./CodeGoToView$saying";
import { CodeGoToView$title } from "./CodeGoToView$title";
import { SdkStrings } from "./SdkStrings";
import { Focus } from "../focus-nodes";

export function CodeGoToView$build(context: BuildContext, editor: CodeEditorController, metrics: CodeBlock$CodeMetrics, width: number, top: number, typed: (string: string) => void, accept: () => void, dismiss: () => void, pick: (int: number) => void) {
    let goTo = editor.goTo;
    let theme = context.theme;
    let places = CodeGoToView$lists(goTo.mode);
    let listed = (goTo.mode === 'symbol' || places) && $eq.collections.count(goTo.entries) > 0;
    let field = new Focus(new TextEntry(goTo.query, typed, places ? CodeGoToView$title(goTo, $eq.collections.count(goTo.places)) : SdkStrings.goTo, places ? SdkStrings.filterPlaces : SdkStrings.goToStart, false, false, null, false, accept), goTo.focusNode, false, (focused: boolean) => {
        if (!focused) dismiss();
    });
    let panel = listed ? CodeGoToView$list(theme, metrics, goTo, width, top, pick) : CodeGoToView$said(theme, metrics, CodeGoToView$saying(editor));
    let coated = new Box(new BoxStyle({ width: SizeValue.fill, background: theme.surface, borderWidth: 1, borderColor: theme.border, cornerRadius: new CornerRadii(theme.shape('medium')), padding: EdgeInsets.symmetric(8, 4), shadow: theme.elevation(2) }), field);
    return new Box(new BoxStyle({ width: width }), new Anchored(coated, panel, 'bottomStart', null, 4, true, null, true, false, listed ? 'listbox' : 'none', listed ? goTo.selected - top | 0 : -1));
}

