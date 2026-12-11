import { $CodeSymbolKindValue } from "../runtime-exports";

export function CodeGoToView$kindOf(kind: $CodeSymbolKindValue) {
    return (() => { const $s = kind; if ($s === 'file') return 'file'; if ((($s === 'module' || $s === 'namespace') || $s === 'package')) return 'module'; if ($s === 'class') return 'class'; if ($s === 'method') return 'method'; if ($s === 'property') return 'property'; if ($s === 'field') return 'field'; if ($s === 'constructor') return 'constructor'; if ($s === 'enum') return 'enum'; if ($s === 'interface') return 'interface'; if ($s === 'function') return 'function'; if ($s === 'variable') return 'variable'; if ($s === 'constant') return 'constant'; if ($s === 'enumMember') return 'enumMember'; if ($s === 'struct') return 'struct'; if ($s === 'event') return 'event'; if ($s === 'operator') return 'operator'; if ($s === 'typeParameter') return 'typeParameter'; return 'value'; })();
}

