import { Box, BoxStyle, BuildContext, Column, CornerRadii, EdgeInsets, Flexible, Row, SizeValue } from "../runtime-exports";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletion } from "./CodeCompletion";
import { CodeCompletionView$border } from "./CodeCompletionView$border";
import { CodeCompletionView$documentation } from "./CodeCompletionView$documentation";
import { CodeCompletionView$option } from "./CodeCompletionView$option";
import { CodeCompletionView$pageMark } from "./CodeCompletionView$pageMark";
import { CodeCompletionView$widthOf } from "./CodeCompletionView$widthOf";

export function CodeCompletionView$build(context: BuildContext, completion: CodeCompletion, metrics: CodeBlock$CodeMetrics, top: number, rows: number, width: number, above: boolean, documentation: string | null, documentationLines: number, pick: (int: number) => void) {
    let theme = context.theme;
    let items = completion.items;
    let columns = $eq$num$saturate(Math.floor(Math.fround(Math.fround(width - CodeCompletionView$widthOf(metrics, 0)) / metrics.columnWidth)));
    let page = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    for (let i = top; i < (top + rows | 0) && i < $eq$collections$count(items); i = i + 1 | 0) {
        let index = i;
        page.add(CodeCompletionView$option(theme, metrics, $eq$collections$item(items, i), i === completion.selected, columns, () => pick(index)));
    }
    let paged = new Row(4, 'start', 'start', false, null, null, { width: SizeValue.fill });
    paged.add(new Flexible(page));
    paged.add(CodeCompletionView$pageMark(theme, metrics, top, rows, $eq$collections$count(items)));
    let list = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    let documented = CodeCompletionView$documentation(context, metrics, documentation, documentationLines, above);
    if (above && !(documented == null)) list.add(documented);
    list.add(paged);
    if (!above && !(documented == null)) list.add(documented);
    return new Box(new BoxStyle({ width: width, background: theme.surface, cornerRadius: new CornerRadii(theme.shape('medium')), borderWidth: CodeCompletionView$border, borderColor: theme.border, elevation: 2, padding: EdgeInsets.symmetric(0, 4), clip: true }), list);
}

