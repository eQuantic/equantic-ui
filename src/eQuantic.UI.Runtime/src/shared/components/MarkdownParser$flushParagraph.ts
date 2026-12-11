import { $eq, MarkdownBlock, MarkdownParser$inline } from "../runtime-exports";

export function MarkdownParser$flushParagraph(paragraph: string, blocks: MarkdownBlock[]) {
    let joined = $eq.text.trim(paragraph);
    if (joined.length === 0) return '';
    let $n0: MarkdownBlock; 
    $eq.collections.listAdd(blocks, ($n0 = new MarkdownBlock(), $n0.kind = 'paragraph', $n0.runs = MarkdownParser$inline(joined), $n0));
    return '';
}

