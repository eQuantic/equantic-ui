import { $eq, Anchored, Box, BoxStyle, BuildContext, CodeBlock$CodeMetrics, CodeEditorController, CodeGoToView$list, CodeGoToView$lists, CodeGoToView$said, CodeGoToView$saying, CodeGoToView$title, CornerRadii, EdgeInsets, SdkStrings, SizeValue, TextEntry } from "../runtime-exports";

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

