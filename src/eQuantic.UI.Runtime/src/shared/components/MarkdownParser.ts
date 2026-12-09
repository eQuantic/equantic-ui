import { $eq, MarkdownBlock, MarkdownBulletMatch, MarkdownCell, MarkdownLinkMatch, MarkdownListItem, MarkdownRow, MarkdownRun } from "../runtime-exports";

export class MarkdownParser {
    static parse(source: string) {
        let blocks: MarkdownBlock[] = [];
        if (!source) return blocks;
        let lines = MarkdownParser.stripComments($eq.text.split($eq.text.replace(source, '\r\n', '\n', 'ordinal'), '\n'));
        let paragraph = '';
        let usedIds: Set<string> = $eq.collections.hashSet<string>();
        for (let i = 0; i < lines.length; i = i + 1 | 0) {
            let line = lines[i];
            let trimmed = $eq.text.trim(line);
            if ($eq.text.startsWith(trimmed, '```', 'ordinal')) {
                paragraph = MarkdownParser.flushParagraph(paragraph, blocks);
                let lang = $eq.text.trim(trimmed.slice(3));
                let body: string[] = [];
                i = i + 1 | 0;
                while (i < lines.length && !$eq.text.startsWith($eq.text.trimStart(lines[i]), '```', 'ordinal')) {
                    $eq.collections.listAdd(body, lines[i]);
                    i = i + 1 | 0;
                }
                let $n0: MarkdownBlock; 
                $eq.collections.listAdd(blocks, ($n0 = new MarkdownBlock(), $n0.kind = 'code', $n0.lang = lang.length === 0 ? 'text' : lang, $n0.raw = $eq.text.join('\n', body), $n0));
                continue;
            }
            if (trimmed.length === 0) {
                paragraph = MarkdownParser.flushParagraph(paragraph, blocks);
                continue;
            }
            if ($eq.text.startsWith(trimmed, '#', 'ordinal')) {
                let level = 0;
                while (level < trimmed.length && trimmed[level] === '#') level = level + 1 | 0;
                if (level <= 6 && level < trimmed.length && trimmed[level] === ' ') {
                    paragraph = MarkdownParser.flushParagraph(paragraph, blocks);
                    let text = $eq.text.trim(trimmed.slice(level));
                    let id = MarkdownParser.slug(text);
                    let unique = id;
                    let n = 1;
                    while (usedIds.has(unique)) {
                        n = n + 1 | 0;
                        unique = id + '-' + $eq.text.format(n, null, undefined, undefined, 'int32');
                    }
                    $eq.collections.setAdd(usedIds, unique);
                    let $n1: MarkdownBlock; 
                    $eq.collections.listAdd(blocks, ($n1 = new MarkdownBlock(), $n1.kind = 'heading', $n1.level = level > 4 ? 4 : level, $n1.text = MarkdownParser.strip(text), $n1.runs = MarkdownParser.inline(text), $n1.id = unique, $n1));
                    continue;
                }
            }
            if (trimmed === '---' || trimmed === '***' || trimmed === '___') {
                paragraph = MarkdownParser.flushParagraph(paragraph, blocks);
                let $n2: MarkdownBlock; 
                $eq.collections.listAdd(blocks, ($n2 = new MarkdownBlock(), $n2.kind = 'rule', $n2));
                continue;
            }
            if ($eq.text.startsWith(trimmed, '|', 'ordinal') && (i + 1 | 0) < lines.length && MarkdownParser.isAlignmentRow(lines[i + 1 | 0])) {
                paragraph = MarkdownParser.flushParagraph(paragraph, blocks);
                let $n3: MarkdownBlock; 
                let table = ($n3 = new MarkdownBlock(), $n3.kind = 'table', $n3);
                for (const cell of $eq.collections.listWalk(MarkdownParser.splitRow(trimmed))) {
                    let $n4: MarkdownCell; 
                    $eq.collections.listAdd(table.head, ($n4 = new MarkdownCell(), $n4.runs = MarkdownParser.inline(cell), $n4));
                }
                i = i + 2 | 0;
                while (i < lines.length && $eq.text.startsWith($eq.text.trim(lines[i]), '|', 'ordinal')) {
                    let row = new MarkdownRow();
                    for (const cell of $eq.collections.listWalk(MarkdownParser.splitRow($eq.text.trim(lines[i])))) {
                        let $n5: MarkdownCell; 
                        $eq.collections.listAdd(row.cells, ($n5 = new MarkdownCell(), $n5.runs = MarkdownParser.inline(cell), $n5));
                    }
                    $eq.collections.listAdd(table.rows, row);
                    i = i + 1 | 0;
                }
                i = i - 1 | 0;
                $eq.collections.listAdd(blocks, table);
                continue;
            }
            if ($eq.text.startsWith(trimmed, '>', 'ordinal')) {
                paragraph = MarkdownParser.flushParagraph(paragraph, blocks);
                let quoted = '';
                while (i < lines.length && $eq.text.startsWith($eq.text.trimStart(lines[i]), '>', 'ordinal')) {
                    let q = $eq.text.trimStart(lines[i]);
                    q = $eq.text.trim(q.slice(1));
                    quoted = quoted.length === 0 ? q : quoted + ' ' + q;
                    i = i + 1 | 0;
                }
                i = i - 1 | 0;
                let $n6: MarkdownBlock; 
                $eq.collections.listAdd(blocks, ($n6 = new MarkdownBlock(), $n6.kind = 'quote', $n6.runs = MarkdownParser.inline($eq.text.trim(quoted)), $n6));
                continue;
            }
            let bullet = MarkdownParser.bulletOf(line);
            if (bullet != null) {
                paragraph = MarkdownParser.flushParagraph(paragraph, blocks);
                let $n7: MarkdownBlock; 
                let list = ($n7 = new MarkdownBlock(), $n7.kind = 'list', $n7);
                while (i < lines.length) {
                    let mark = MarkdownParser.bulletOf(lines[i]);
                    if (mark == null) {
                        if (list.items.length > 0 && $eq.text.startsWith(lines[i], '  ', 'ordinal') && $eq.text.trim(lines[i]).length > 0 && !$eq.text.startsWith($eq.text.trimStart(lines[i]), '```', 'ordinal')) {
                            let last = (($0) => $0[$0.length - 1])(list.items);
                            for (const run of $eq.collections.listWalk(MarkdownParser.inline(' ' + $eq.text.trim(lines[i])))) $eq.collections.listAdd(last.runs, run);
                            i = i + 1 | 0;
                            continue;
                        }
                        break;
                    }
                    let indent = lines[i].length - $eq.text.trimStart(lines[i]).length | 0;
                    let $n8: MarkdownListItem; 
                    $eq.collections.listAdd(list.items, ($n8 = new MarkdownListItem(), $n8.runs = MarkdownParser.inline(mark.content), $n8.depth = indent >= 2 ? 1 : 0, $n8.marker = mark.marker, $n8));
                    i = i + 1 | 0;
                }
                i = i - 1 | 0;
                $eq.collections.listAdd(blocks, list);
                continue;
            }
            paragraph = paragraph.length === 0 ? trimmed : paragraph + ' ' + trimmed;
        }
        MarkdownParser.flushParagraph(paragraph, blocks);
        return blocks;
    }

    static slug(text: string) {
        let plain = $eq.text.toLower(MarkdownParser.strip(text), true);
        let slug = '';
        for (let i = 0; i < plain.length; i = i + 1 | 0) {
            let ch = plain[i];
            if ((/^\p{L}$/u.test(ch)) || (/^\p{Nd}$/u.test(ch))) slug += ch; else if (slug.length > 0 && slug[slug.length - 1] !== '-') slug += '-';
        }
        while (slug.length > 0 && slug[slug.length - 1] === '-') slug = slug.slice(0, slug.length - 1 | 0);
        return slug;
    }

    static flushParagraph(paragraph: string, blocks: MarkdownBlock[]) {
        let joined = $eq.text.trim(paragraph);
        if (joined.length === 0) return '';
        let $n9: MarkdownBlock; 
        $eq.collections.listAdd(blocks, ($n9 = new MarkdownBlock(), $n9.kind = 'paragraph', $n9.runs = MarkdownParser.inline(joined), $n9));
        return '';
    }

    static stripComments(lines: string[]) {
        let clean: string[] = [];
        let fenced = false;
        let open = false;
        for (let i = 0; i < lines.length; i = i + 1 | 0) {
            let line = lines[i];
            if ($eq.text.startsWith($eq.text.trimStart(line), '```', 'ordinal')) {
                fenced = !fenced;
                $eq.collections.listAdd(clean, line);
                continue;
            }
            if (fenced) {
                $eq.collections.listAdd(clean, line);
                continue;
            }
            let text = line;
            if (open) {
                let close = $eq.text.indexOf(text, '-->', 'ordinal');
                if (close < 0) {
                    $eq.collections.listAdd(clean, '');
                    continue;
                }
                text = text.slice(close + 3 | 0);
                open = false;
            }
            while (true) {
                let start = $eq.text.indexOf(text, '<!--', 'ordinal');
                if (start < 0) break;
                let end = $eq.text.indexOf(text, '-->', start, 'ordinal');
                if (end < 0) {
                    text = text.slice(0, start);
                    open = true;
                    break;
                }
                text = text.slice(0, start) + text.slice(end + 3 | 0);
            }
            $eq.collections.listAdd(clean, $eq.text.trimEnd(text));
        }
        return clean;
    }

    static isAlignmentRow(line: string) {
        let t = $eq.text.trim(line);
        if (!$eq.text.startsWith(t, '|', 'ordinal')) return false;
        let hasDash = false;
        for (let i = 0; i < t.length; i = i + 1 | 0) {
            let ch = t[i];
            if (ch === '-') hasDash = true; else if (ch !== '|' && ch !== ':' && ch !== ' ') return false;
        }
        return hasDash;
    }

    static splitRow(line: string) {
        let cells: string[] = [];
        let t = $eq.text.trim(line);
        if (t.length > 0 && t[0] === '|') t = t.slice(1);
        if (t.length > 0 && t[t.length - 1] === '|') t = t.slice(0, t.length - 1 | 0);
        let cell = '';
        let inCode = false;
        for (let i = 0; i < t.length; i = i + 1 | 0) {
            let ch = t[i];
            if (ch === '`') inCode = !inCode;
            if (ch === '|' && !inCode) {
                $eq.collections.listAdd(cells, $eq.text.trim(cell));
                cell = '';
                continue;
            }
            cell += ch;
        }
        $eq.collections.listAdd(cells, $eq.text.trim(cell));
        return cells;
    }

    static bulletOf(line: string) {
        let t = $eq.text.trimStart(line);
        if ($eq.text.startsWith(t, '- ', 'ordinal') || $eq.text.startsWith(t, '* ', 'ordinal')) {
            let $n10: MarkdownBulletMatch; 
            return ($n10 = new MarkdownBulletMatch(), $n10.marker = '•', $n10.content = $eq.text.trim(t.slice(2)), $n10);
        }
        let digits = 0;
        while (digits < t.length && (/^\p{Nd}$/u.test(t[digits]))) digits = digits + 1 | 0;
        if (digits > 0 && (digits + 1 | 0) < t.length && t[digits] === '.' && t[digits + 1 | 0] === ' ') {
            let $n11: MarkdownBulletMatch; 
            return ($n11 = new MarkdownBulletMatch(), $n11.marker = t.slice(0, digits) + '.', $n11.content = $eq.text.trim(t.slice(digits + 2 | 0)), $n11);
        }
        return null;
    }

    static inline(text: string): MarkdownRun[] {
        let runs: MarkdownRun[] = [];
        if (!text) return runs;
        let buffer = '';
        let i = 0;
        while (i < text.length) {
            let c = text[i];
            if (c === '`') {
                let end = $eq.text.indexOfChar(text, '`', i + 1 | 0);
                if (end > i) {
                    buffer = MarkdownParser.flushText(runs, buffer);
                    let $n12: MarkdownRun; 
                    $eq.collections.listAdd(runs, ($n12 = new MarkdownRun(), $n12.text = text.slice(i + 1 | 0, end), $n12.code = true, $n12));
                    i = end + 1 | 0;
                    continue;
                }
            } else if (c === '!' && (i + 1 | 0) < text.length && text[i + 1 | 0] === '[') {
                let image = MarkdownParser.matchLink(text, i + 1 | 0);
                if (image != null) {
                    buffer = MarkdownParser.flushText(runs, buffer);
                    MarkdownParser.addLinkRuns(runs, image.label.length === 0 ? image.href : image.label, image.href);
                    i = image.end;
                    continue;
                }
            } else if (c === '[') {
                let link = MarkdownParser.matchLink(text, i);
                if (link != null) {
                    buffer = MarkdownParser.flushText(runs, buffer);
                    MarkdownParser.addLinkRuns(runs, link.label, link.href);
                    i = link.end;
                    continue;
                }
            } else if (c === '*' && (i + 1 | 0) < text.length && text[i + 1 | 0] === '*') {
                let end = $eq.text.indexOf(text, '**', i + 2 | 0, 'ordinal');
                if (end > i) {
                    buffer = MarkdownParser.flushText(runs, buffer);
                    for (const run of $eq.collections.listWalk(MarkdownParser.inline(text.slice(i + 2 | 0, end)))) {
                        run.bold = true;
                        $eq.collections.listAdd(runs, run);
                    }
                    i = end + 2 | 0;
                    continue;
                }
            } else if (c === '*') {
                let end = -1;
                for (let scan = i + 1 | 0; scan < text.length; scan = scan + 1 | 0) {
                    if (text[scan] !== '*') continue;
                    if ((scan + 1 | 0) < text.length && text[scan + 1 | 0] === '*') {
                        scan = scan + 1 | 0;
                        continue;
                    }
                    end = scan;
                    break;
                }
                if (end > (i + 1 | 0)) {
                    buffer = MarkdownParser.flushText(runs, buffer);
                    for (const run of $eq.collections.listWalk(MarkdownParser.inline(text.slice(i + 1 | 0, end)))) {
                        run.italic = true;
                        $eq.collections.listAdd(runs, run);
                    }
                    i = end + 1 | 0;
                    continue;
                }
            }
            buffer += c;
            i = i + 1 | 0;
        }
        MarkdownParser.flushText(runs, buffer);
        return runs;
    }

    static strip(text: string) {
        let flat = '';
        for (const run of $eq.collections.listWalk(MarkdownParser.inline(text))) flat += run.text;
        return flat;
    }

    static flushText(runs: MarkdownRun[], buffer: string) {
        if (buffer.length > 0) {
            let $n13: MarkdownRun; 
            $eq.collections.listAdd(runs, ($n13 = new MarkdownRun(), $n13.text = buffer, $n13));
        }
        return '';
    }

    static matchLink(text: string, open: number) {
        let close = $eq.text.indexOfChar(text, ']', open + 1 | 0);
        if (close <= open || (close + 1 | 0) >= text.length || text[close + 1 | 0] !== '(') return null;
        let hrefEnd = $eq.text.indexOfChar(text, ')', close + 2 | 0);
        if (hrefEnd <= close) return null;
        let $n14: MarkdownLinkMatch; 
        return ($n14 = new MarkdownLinkMatch(), $n14.label = text.slice(open + 1 | 0, close), $n14.href = text.slice(close + 2 | 0, hrefEnd), $n14.end = hrefEnd + 1 | 0, $n14);
    }

    static addLinkRuns(runs: MarkdownRun[], label: string, href: string) {
        let inner = MarkdownParser.inline(label);
        if (inner.length === 0) {
            let $n15: MarkdownRun; 
            $eq.collections.listAdd(runs, ($n15 = new MarkdownRun(), $n15.text = label, $n15.href = href, $n15));
            return;
        }
        for (const run of $eq.collections.listWalk(inner)) {
            run.href = href;
            $eq.collections.listAdd(runs, run);
        }
    }
}

