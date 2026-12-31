import { Box, BoxStyle, Column, EdgeInsets, SizeValue, Space, Text } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeGoTo } from "./CodeGoTo";
import { CodeGoToView$entry } from "./CodeGoToView$entry";
import { CodeGoToView$lists } from "./CodeGoToView$lists";
import { CodeGoToView$pageRows } from "./CodeGoToView$pageRows";
import { CodeGoToView$panel } from "./CodeGoToView$panel";
import { CodeGoToView$title } from "./CodeGoToView$title";
import { SdkStrings } from "./SdkStrings";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { saturate as $eq$num$saturate } from "../../utils/overflow";

export function CodeGoToView$list(theme: any, metrics: CodeBlock$CodeMetrics, goTo: CodeGoTo, width: number, top: number, pick: (int: number) => void) {
    let entries = goTo.entries;
    let columns = $eq$num$saturate(Math.floor(Math.fround(Math.fround(Math.fround(Math.fround(width - Math.fround(2 * 8)) - metrics.lineHeight) - 4) / metrics.columnWidth)));
    let page = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    let heading = CodeGoToView$lists(goTo.mode) ? CodeGoToView$title(goTo, $eq$collections$count(entries)) : SdkStrings.symbolsCount($eq$collections$count(entries));
    page.add(new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)) }), new Text(heading, 'labelSmall', theme.textMuted, 1)));
    for (let i = top; i < (top + CodeGoToView$pageRows | 0) && i < $eq$collections$count(entries); i = i + 1 | 0) {
        let index = i;
        page.add(CodeGoToView$entry(theme, metrics, $eq$collections$item(entries, i), i === goTo.selected, columns, () => pick(index)));
    }
    return CodeGoToView$panel(theme, page);
}

