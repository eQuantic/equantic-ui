import { $eq, Anchored, Box, BoxStyle, BuildContext, CornerRadii, EdgeInsets, SizeValue, TextEntry } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGoToView$list } from "./CodeGoToView$list";
import { CodeGoToView$lists } from "./CodeGoToView$lists";
import { CodeGoToView$said } from "./CodeGoToView$said";
import { CodeGoToView$saying } from "./CodeGoToView$saying";
import { CodeGoToView$title } from "./CodeGoToView$title";
import { SdkStrings } from "./SdkStrings";

export function CodeGoToView$build(context: BuildContext, editor: CodeEditorController, metrics: CodeBlock$CodeMetrics, width: number, top: number, typed: (string: string) => void, accept: () => void, dismiss: () => void, pick: (int: number) => void) {
    let goTo = editor.goTo;
    let theme = context.theme;
    let places = CodeGoToView$lists(goTo.mode);
    let listed = (goTo.mode === 'symbol' || places) && $eq.collections.count(goTo.entries) > 0;
    let field = new TextEntry(goTo.query, typed, { label: places ? CodeGoToView$title(goTo, $eq.collections.count(goTo.places)) : SdkStrings.goTo, placeholder: places ? SdkStrings.filterPlaces : SdkStrings.goToStart, autofocus: true, onSubmit: accept, onFocusChanged: (focused: boolean) => {
        if (!focused) dismiss();
    } });
    let panel = listed ? CodeGoToView$list(theme, metrics, goTo, width, top, pick) : CodeGoToView$said(theme, metrics, CodeGoToView$saying(editor));
    let coated = new Box(new BoxStyle({ width: SizeValue.fill, background: theme.surface, borderWidth: 1, borderColor: theme.border, cornerRadius: new CornerRadii(theme.shape('medium')), padding: EdgeInsets.symmetric(8, 4), shadow: theme.elevation(2) }), field);
    return new Box(new BoxStyle({ width: width }), new Anchored(coated, panel, { open: true, panelRole: listed ? 'listbox' : 'none', activeIndex: listed ? goTo.selected - top | 0 : -1, matchAnchorWidth: true }));
}

