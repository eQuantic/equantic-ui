import { $CodeDiagnosticSeverityValue } from "../runtime-exports";

export function CodeHoverCard$severityColor(theme: any, severity: $CodeDiagnosticSeverityValue) {
    return (() => { const $s = severity; if ($s === 'error') return theme.colors('destructive').base; if ($s === 'warning') return theme.colors('warning').base; if ($s === 'information') return theme.colors('info').base; return theme.textMuted; })();
}

