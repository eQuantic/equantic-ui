import { $eq, Box, BoxStyle, BuildContext, ExcludeSemantics, Pinned, Positioned, Pressable, SizeValue, Stack } from "../runtime-exports";
import { CodeBlock } from "./CodeBlock";
import { CodePinnedLine } from "./CodePinnedLine";
import { CodePinnedScopesView$heightOf } from "./CodePinnedScopesView$heightOf";

export function CodePinnedScopesView$build(context: BuildContext, block: CodeBlock, lines: CodePinnedLine[], lineHeight: number, scrolled: number, pressed: (int: number) => void) {
    let layer = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fixed(0) });
    if ($eq.collections.count(lines) > 0) {
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
        layer.add(new Positioned(($n0 = new Box(new BoxStyle({ width: SizeValue.fill, height: 1, background: block.onSurface(context.theme.borderStrong) })), $n1 = CodePinnedScopesView$heightOf(lines, lineHeight), $n2 = 0, $n3 = 0, $n0), $n1, $n3, null, $n2));
    }
    for (let i = $eq.collections.count(lines) - 1 | 0; i >= 0; i = i - 1 | 0) {
        let line = $eq.collections.item(lines, i).line;
        let $n4: any; let $n5: any; let $n6: any; let $n7: any; 
        layer.add(new Positioned(($n4 = new Pressable(block.pinnedLine(context, line, scrolled), () => pressed(line), null, null, false, null, 'button', false), $n5 = $eq.collections.item(lines, i).top, $n6 = 0, $n7 = 0, $n4), $n5, $n7, null, $n6));
    }
    return new Pinned(new ExcludeSemantics(layer));
}

