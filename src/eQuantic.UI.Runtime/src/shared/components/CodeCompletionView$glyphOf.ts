import { $CodeCompletionKindValue } from "../runtime-exports";

export function CodeCompletionView$glyphOf(kind: $CodeCompletionKindValue) {
    return (() => { const $s = kind; if ((($s === 'method' || $s === 'function') || $s === 'constructor')) return 'm'; if (($s === 'field' || $s === 'variable')) return 'v'; if ($s === 'property') return 'p'; if ($s === 'event') return 'e'; if ($s === 'class') return 'C'; if ($s === 'struct') return 'S'; if ($s === 'interface') return 'I'; if ($s === 'enum') return 'E'; if ($s === 'typeParameter') return 'T'; if ($s === 'module') return 'N'; if (($s === 'enumMember' || $s === 'constant')) return 'c'; if ((($s === 'value' || $s === 'unit') || $s === 'color')) return '#'; if ($s === 'keyword') return 'k'; if ($s === 'snippet') return 's'; if ($s === 'operator') return 'o'; if ($s === 'reference') return 'r'; if ($s === 'file') return 'f'; if ($s === 'folder') return 'd'; return 'a'; })();
}

