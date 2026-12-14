import { $CodeCompletionKindValue } from "../runtime-exports";

export function CodeCompletionView$inkOf(kind: $CodeCompletionKindValue) {
    return (() => { const $s = kind; if (((($s === 'method' || $s === 'function') || $s === 'constructor') || $s === 'event')) return 'function'; if (((((($s === 'class' || $s === 'struct') || $s === 'interface') || $s === 'enum') || $s === 'typeParameter') || $s === 'module')) return 'type'; if ($s === 'property') return 'property'; if (($s === 'enumMember' || $s === 'constant')) return 'constant'; if ((($s === 'value' || $s === 'unit') || $s === 'color')) return 'number'; if (($s === 'keyword' || $s === 'snippet')) return 'keyword'; if ($s === 'operator') return 'operator'; return 'plain'; })();
}

