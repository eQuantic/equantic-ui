import { typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { endsWith as $eq$text$endsWith, indexOf as $eq$text$indexOf, indexOfChar as $eq$text$indexOfChar, replace as $eq$text$replace, startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { split as $eq$text$split } from "../../utils/string-split";
import { trim as $eq$text$trim } from "../../utils/white-space";
import { MermaidEdge } from "./MermaidEdge";
import { MermaidEdgeRef } from "./MermaidEdgeRef";
import { MermaidGraph } from "./MermaidGraph";
import { MermaidMessage } from "./MermaidMessage";
import { MermaidNode } from "./MermaidNode";
import { MermaidNodeRef } from "./MermaidNodeRef";

export class MermaidParser {
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (MermaidParser.$slots === null) {
            if (MermaidParser.$failure !== null) throw MermaidParser.$failure;
            let $slots: any = MermaidParser.$slots = {};
            try {
                $slots.skipWords = null;
                $slots.messageArrows = null;
                $slots.skipWords = ['subgraph', 'end', 'style', 'classDef', 'class', 'click', 'linkStyle', 'direction'];
                $slots.messageArrows = ['-->>', '->>', '-->', '->'];
            } catch ($error) {
                MermaidParser.$slots = null;
                throw MermaidParser.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Components.MermaidParser', $error);
            }
        }
        return MermaidParser.$slots;
    }

    static get skipWords(): string[] {
        return MermaidParser.$init().skipWords;
    }

    static set skipWords(value: string[]) {
        MermaidParser.$init().skipWords = value;
    }

    static get messageArrows(): string[] {
        return MermaidParser.$init().messageArrows;
    }

    static set messageArrows(value: string[]) {
        MermaidParser.$init().messageArrows = value;
    }

    static parse(source: string) {
        if (!source) return null;
        let lines = $eq$text$split($eq$text$replace(source, '\r\n', '\n', 'ordinal'), '\n');
        let graph = MermaidParser.headerOf(lines);
        if (graph == null) return null;
        for (let i = 0; i < lines.length; i = i + 1 | 0) {
            let line = $eq$text$trim(MermaidParser.stripComment(lines[i]));
            if (line.length === 0) continue;
            if (MermaidParser.isHeader(line)) continue;
            if (graph.kind === 'sequence') MermaidParser.parseSequenceLine(graph, line); else MermaidParser.parseFlowchartLine(graph, line);
        }
        if (graph.kind === 'sequence') return graph.messages.length === 0 && graph.nodes.length === 0 ? null : graph;
        return graph.nodes.length === 0 ? null : graph;
    }

    static headerOf(lines: string[]) {
        for (let i = 0; i < lines.length; i = i + 1 | 0) {
            let line = $eq$text$trim(MermaidParser.stripComment(lines[i]));
            if (line.length === 0) continue;
            if ($eq$text$startsWith(line, 'sequenceDiagram', 'ordinal')) {
                let $n0: MermaidGraph; 
                return ($n0 = new MermaidGraph(), $n0.kind = 'sequence', $n0);
            }
            let rest = '';
            if ($eq$text$startsWith(line, 'flowchart', 'ordinal')) rest = $eq$text$trim(line.slice(9)); else if ($eq$text$startsWith(line, 'graph', 'ordinal')) rest = $eq$text$trim(line.slice(5)); else return null;
            if (rest === 'TD' || rest === 'TB') {
                let $n1: MermaidGraph; 
                return ($n1 = new MermaidGraph(), $n1.vertical = true, $n1);
            }
            if (rest === 'LR') {
                let $n2: MermaidGraph; 
                return ($n2 = new MermaidGraph(), $n2.vertical = false, $n2);
            }
            return null;
        }
        return null;
    }

    static isHeader(line: string) {
        return $eq$text$startsWith(line, 'sequenceDiagram', 'ordinal') || $eq$text$startsWith(line, 'flowchart', 'ordinal') || $eq$text$startsWith(line, 'graph', 'ordinal');
    }

    static stripComment(line: string) {
        let at = $eq$text$indexOf(line, '%%', 'ordinal');
        return at < 0 ? line : line.slice(0, at);
    }

    static parseFlowchartLine(graph: MermaidGraph, line: string) {
        for (const skip of MermaidParser.skipWords) if (line === skip || $eq$text$startsWith(line, skip + ' ', 'ordinal')) return;
        let text = $eq$text$endsWith(line, ';', 'ordinal') ? line.slice(0, line.length - 1 | 0) : line;
        let from = MermaidParser.nodeRefAt(text, 0);
        if (from == null) return;
        MermaidParser.declare(graph, from);
        let pos = from.end;
        let current = from.id;
        while (true) {
            pos = MermaidParser.skipSpaces(text, pos);
            if (pos >= text.length) break;
            let edge = MermaidParser.edgeRefAt(text, pos);
            if (edge == null) break;
            pos = MermaidParser.skipSpaces(text, edge.end);
            let to = MermaidParser.nodeRefAt(text, pos);
            if (to == null) break;
            MermaidParser.declare(graph, to);
            let $n3: MermaidEdge; 
            $eq$collections$listAdd(graph.edges, ($n3 = new MermaidEdge(), $n3.from = current, $n3.to = to.id, $n3.label = edge.label, $n3.arrow = edge.arrow, $n3));
            current = to.id;
            pos = to.end;
        }
    }

    static declare(graph: MermaidGraph, nodeRef: MermaidNodeRef) {
        for (const known of $eq$collections$listWalk(graph.nodes)) {
            if (known.id !== nodeRef.id) continue;
            if (nodeRef.shaped) {
                known.label = nodeRef.label;
                known.shape = nodeRef.shape;
            }
            return;
        }
        let $n4: MermaidNode; 
        $eq$collections$listAdd(graph.nodes, ($n4 = new MermaidNode(), $n4.id = nodeRef.id, $n4.label = nodeRef.label.length === 0 ? nodeRef.id : nodeRef.label, $n4.shape = nodeRef.shape, $n4));
    }

    static skipSpaces(text: string, pos: number) {
        while (pos < text.length && text[pos] === ' ') pos = pos + 1 | 0;
        return pos;
    }

    static isIdChar(c: string) {
        return (/^\p{L}$/u.test(c)) || (/^\p{Nd}$/u.test(c)) || c === '_';
    }

    static nodeRefAt(text: string, pos: number) {
        let start = MermaidParser.skipSpaces(text, pos);
        let end = start;
        while (end < text.length && MermaidParser.isIdChar(text[end])) end = end + 1 | 0;
        if (end === start) return null;
        let $n5: MermaidNodeRef; 
        let node = ($n5 = new MermaidNodeRef(), $n5.id = text.slice(start, end), $n5.end = end, $n5);
        if (end >= text.length) return node;
        let c = text[end];
        if (c === '[') return MermaidParser.closeShape(text, end + 1 | 0, ']', 'rect', node);
        if (c === '{') return MermaidParser.closeShape(text, end + 1 | 0, '}', 'diamond', node);
        if (c === '(') {
            if ((end + 1 | 0) < text.length && text[end + 1 | 0] === '(') return MermaidParser.closeShape(text, end + 2 | 0, '))', 'circle', node);
            return MermaidParser.closeShape(text, end + 1 | 0, ')', 'rounded', node);
        }
        return node;
    }

    static closeShape(text: string, from: number, closer: string, shape: string, node: MermaidNodeRef) {
        let close = $eq$text$indexOf(text, closer, from, 'ordinal');
        if (close < 0) return null;
        let label = $eq$text$trim(text.slice(from, close));
        if ($eq$text$startsWith(label, '"', 'ordinal') && $eq$text$endsWith(label, '"', 'ordinal') && label.length >= 2) label = label.slice(1, label.length - 1 | 0);
        node.label = label;
        node.shape = shape;
        node.shaped = true;
        node.end = close + closer.length | 0;
        return node;
    }

    static edgeRefAt(text: string, pos: number) {
        let i = pos;
        let body = 0;
        while (i < text.length && (text[i] === '-' || text[i] === '=' || text[i] === '.')) {
            body = body + 1 | 0;
            i = i + 1 | 0;
        }
        if (body < 2) return null;
        let arrow = i < text.length && text[i] === '>';
        if (arrow) i = i + 1 | 0;
        let $n6: MermaidEdgeRef; 
        let edge = ($n6 = new MermaidEdgeRef(), $n6.arrow = arrow, $n6.end = i, $n6);
        let after = MermaidParser.skipSpaces(text, i);
        if (after < text.length && text[after] === '|') {
            let close = $eq$text$indexOfChar(text, '|', after + 1 | 0);
            if (close > after) {
                edge.label = $eq$text$trim(text.slice(after + 1 | 0, close));
                edge.end = close + 1 | 0;
            }
        }
        return edge;
    }

    static parseSequenceLine(graph: MermaidGraph, line: string) {
        if ($eq$text$startsWith(line, 'participant ', 'ordinal') || $eq$text$startsWith(line, 'actor ', 'ordinal')) {
            let rest = $eq$text$trim(line.slice(line.indexOf(' ') + 1 | 0));
            let alias = rest;
            let display = rest;
            let asAt = $eq$text$indexOf(rest, ' as ', 'ordinal');
            if (asAt > 0) {
                alias = $eq$text$trim(rest.slice(0, asAt));
                display = $eq$text$trim(rest.slice(asAt + 4 | 0));
            }
            MermaidParser.declareParticipant(graph, alias, display);
            return;
        }
        let colon = line.indexOf(':');
        if (colon <= 0) return;
        let head = $eq$text$trim(line.slice(0, colon));
        let label = $eq$text$trim(line.slice(colon + 1 | 0));
        for (const arrow of MermaidParser.messageArrows) {
            let at = $eq$text$indexOf(head, arrow, 'ordinal');
            if (at <= 0) continue;
            let from = $eq$text$trim(head.slice(0, at));
            let to = $eq$text$trim(head.slice(at + arrow.length | 0));
            if (from.length === 0 || to.length === 0) return;
            MermaidParser.declareParticipant(graph, from, from);
            MermaidParser.declareParticipant(graph, to, to);
            let $n7: MermaidMessage; 
            $eq$collections$listAdd(graph.messages, ($n7 = new MermaidMessage(), $n7.from = from, $n7.to = to, $n7.label = label, $n7.dashed = $eq$text$startsWith(arrow, '--', 'ordinal'), $n7));
            return;
        }
    }

    static declareParticipant(graph: MermaidGraph, id: string, display: string) {
        for (const known of $eq$collections$listWalk(graph.nodes)) if (known.id === id) return;
        let $n8: MermaidNode; 
        $eq$collections$listAdd(graph.nodes, ($n8 = new MermaidNode(), $n8.id = id, $n8.label = display, $n8.shape = 'rect', $n8));
    }
}

