import { $eq, Box, BoxStyle, BuildContext, ExcludeSemantics, Pinned, Positioned, Pressable, SizeValue, Stack } from "../runtime-exports";
import { CodeBlock } from "./CodeBlock";
import { CodePinnedLine } from "./CodePinnedLine";
import { CodePinnedScopesView$heightOf } from "./CodePinnedScopesView$heightOf";

export function CodePinnedScopesView$build(context: BuildContext, block: CodeBlock, lines: CodePinnedLine[], lineHeight: number, scrolled: number, pressed: (int: number) => void) {
    let layer = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fixed(0) });
    if ($eq.collections.count(lines) > 0) layer.add(new Positioned(new Box(new BoxStyle({ width: SizeValue.fill, height: 1, background: block.onSurface(context.theme.borderStrong) })), CodePinnedScopesView$heightOf(lines, lineHeight), 0, null, 0));
    for (let i = $eq.collections.count(lines) - 1 | 0; i >= 0; i = i - 1 | 0) {
        let line = $eq.collections.item(lines, i).line;
        layer.add(new Positioned(new Pressable(block.pinnedLine(context, line, scrolled), () => pressed(line), null, null, false, null, 'button', false), $eq.collections.item(lines, i).top, 0, null, 0));
    }
    return new Pinned(new ExcludeSemantics(layer));
}

