import { MarkdownBlock } from "./MarkdownBlock";
import { MarkdownCell } from "./MarkdownCell";
import { MarkdownListItem } from "./MarkdownListItem";
import { MarkdownParser$bulletOf } from "./MarkdownParser$bulletOf";
import { MarkdownParser$flushParagraph } from "./MarkdownParser$flushParagraph";
import { MarkdownParser$inline } from "./MarkdownParser$inline";
import { MarkdownParser$isAlignmentRow } from "./MarkdownParser$isAlignmentRow";
import { MarkdownParser$slug } from "./MarkdownParser$slug";
import { MarkdownParser$splitRow } from "./MarkdownParser$splitRow";
import { MarkdownParser$strip } from "./MarkdownParser$strip";
import { MarkdownParser$stripComments } from "./MarkdownParser$stripComments";
import { MarkdownRow } from "./MarkdownRow";
import { setAdd as $eq$collections$setAdd } from "../../utils/collections";
import { hashSet as $eq$collections$hashSet } from "../../utils/hash-set";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { replace as $eq$text$replace, startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { split as $eq$text$split } from "../../utils/string-split";
import { join as $eq$text$join } from "../../utils/string-statics";
import { trim as $eq$text$trim, trimStart as $eq$text$trimStart } from "../../utils/white-space";

export function MarkdownParser$parse(source: string) {
    let blocks: MarkdownBlock[] = [];
    if (!source) return blocks;
    let lines = MarkdownParser$stripComments($eq$text$split($eq$text$replace(source, '\r\n', '\n', 'ordinal'), '\n'));
    let paragraph = '';
    let usedIds: Set<string> = $eq$collections$hashSet<string>();
    for (let i = 0; i < lines.length; i = i + 1 | 0) {
        let line = lines[i];
        let trimmed = $eq$text$trim(line);
        if ($eq$text$startsWith(trimmed, '```', 'ordinal')) {
            paragraph = MarkdownParser$flushParagraph(paragraph, blocks);
            let lang = $eq$text$trim(trimmed.slice(3));
            let body: string[] = [];
            i = i + 1 | 0;
            while (i < lines.length && !$eq$text$startsWith($eq$text$trimStart(lines[i]), '```', 'ordinal')) {
                $eq$collections$listAdd(body, lines[i]);
                i = i + 1 | 0;
            }
            let $n0: MarkdownBlock; 
            $eq$collections$listAdd(blocks, ($n0 = new MarkdownBlock(), $n0.kind = 'code', $n0.lang = lang.length === 0 ? 'text' : lang, $n0.raw = $eq$text$join('\n', body), $n0));
            continue;
        }
        if (trimmed.length === 0) {
            paragraph = MarkdownParser$flushParagraph(paragraph, blocks);
            continue;
        }
        if ($eq$text$startsWith(trimmed, '#', 'ordinal')) {
            let level = 0;
            while (level < trimmed.length && trimmed[level] === '#') level = level + 1 | 0;
            if (level <= 6 && level < trimmed.length && trimmed[level] === ' ') {
                paragraph = MarkdownParser$flushParagraph(paragraph, blocks);
                let text = $eq$text$trim(trimmed.slice(level));
                let id = MarkdownParser$slug(text);
                let unique = id;
                let n = 1;
                while (usedIds.has(unique)) {
                    n = n + 1 | 0;
                    unique = id + '-' + $eq$text$plain(n, 'int32');
                }
                $eq$collections$setAdd(usedIds, unique);
                let $n1: MarkdownBlock; 
                $eq$collections$listAdd(blocks, ($n1 = new MarkdownBlock(), $n1.kind = 'heading', $n1.level = level > 4 ? 4 : level, $n1.text = MarkdownParser$strip(text), $n1.runs = MarkdownParser$inline(text), $n1.id = unique, $n1));
                continue;
            }
        }
        if (trimmed === '---' || trimmed === '***' || trimmed === '___') {
            paragraph = MarkdownParser$flushParagraph(paragraph, blocks);
            let $n2: MarkdownBlock; 
            $eq$collections$listAdd(blocks, ($n2 = new MarkdownBlock(), $n2.kind = 'rule', $n2));
            continue;
        }
        if ($eq$text$startsWith(trimmed, '|', 'ordinal') && (i + 1 | 0) < lines.length && MarkdownParser$isAlignmentRow(lines[i + 1 | 0])) {
            paragraph = MarkdownParser$flushParagraph(paragraph, blocks);
            let $n3: MarkdownBlock; 
            let table = ($n3 = new MarkdownBlock(), $n3.kind = 'table', $n3);
            for (const cell of $eq$collections$listWalk(MarkdownParser$splitRow(trimmed))) {
                let $n4: MarkdownCell; 
                $eq$collections$listAdd(table.head, ($n4 = new MarkdownCell(), $n4.runs = MarkdownParser$inline(cell), $n4));
            }
            i = i + 2 | 0;
            while (i < lines.length && $eq$text$startsWith($eq$text$trim(lines[i]), '|', 'ordinal')) {
                let row = new MarkdownRow();
                for (const cell of $eq$collections$listWalk(MarkdownParser$splitRow($eq$text$trim(lines[i])))) {
                    let $n5: MarkdownCell; 
                    $eq$collections$listAdd(row.cells, ($n5 = new MarkdownCell(), $n5.runs = MarkdownParser$inline(cell), $n5));
                }
                $eq$collections$listAdd(table.rows, row);
                i = i + 1 | 0;
            }
            i = i - 1 | 0;
            $eq$collections$listAdd(blocks, table);
            continue;
        }
        if ($eq$text$startsWith(trimmed, '>', 'ordinal')) {
            paragraph = MarkdownParser$flushParagraph(paragraph, blocks);
            let quoted = '';
            while (i < lines.length && $eq$text$startsWith($eq$text$trimStart(lines[i]), '>', 'ordinal')) {
                let q = $eq$text$trimStart(lines[i]);
                q = $eq$text$trim(q.slice(1));
                quoted = quoted.length === 0 ? q : quoted + ' ' + q;
                i = i + 1 | 0;
            }
            i = i - 1 | 0;
            let $n6: MarkdownBlock; 
            $eq$collections$listAdd(blocks, ($n6 = new MarkdownBlock(), $n6.kind = 'quote', $n6.runs = MarkdownParser$inline($eq$text$trim(quoted)), $n6));
            continue;
        }
        let bullet = MarkdownParser$bulletOf(line);
        if (bullet != null) {
            paragraph = MarkdownParser$flushParagraph(paragraph, blocks);
            let $n7: MarkdownBlock; 
            let list = ($n7 = new MarkdownBlock(), $n7.kind = 'list', $n7);
            while (i < lines.length) {
                let mark = MarkdownParser$bulletOf(lines[i]);
                if (mark == null) {
                    if (list.items.length > 0 && $eq$text$startsWith(lines[i], '  ', 'ordinal') && $eq$text$trim(lines[i]).length > 0 && !$eq$text$startsWith($eq$text$trimStart(lines[i]), '```', 'ordinal')) {
                        let last = (($0) => $0[$0.length - 1])(list.items);
                        for (const run of $eq$collections$listWalk(MarkdownParser$inline(' ' + $eq$text$trim(lines[i])))) $eq$collections$listAdd(last.runs, run);
                        i = i + 1 | 0;
                        continue;
                    }
                    break;
                }
                let indent = lines[i].length - $eq$text$trimStart(lines[i]).length | 0;
                let $n8: MarkdownListItem; 
                $eq$collections$listAdd(list.items, ($n8 = new MarkdownListItem(), $n8.runs = MarkdownParser$inline(mark.content), $n8.depth = indent >= 2 ? 1 : 0, $n8.marker = mark.marker, $n8));
                i = i + 1 | 0;
            }
            i = i - 1 | 0;
            $eq$collections$listAdd(blocks, list);
            continue;
        }
        paragraph = paragraph.length === 0 ? trimmed : paragraph + ' ' + trimmed;
    }
    MarkdownParser$flushParagraph(paragraph, blocks);
    return blocks;
}

