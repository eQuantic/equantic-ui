import { CodeGoTo } from "./CodeGoTo";
import { SdkStrings } from "./SdkStrings";

export function CodeGoToView$title(goTo: CodeGoTo, count: number) {
    return goTo.mode === 'references' ? SdkStrings.referencesCount(count) : (() => { const $s = goTo.definitionKind; if ($s === 'declaration') return SdkStrings.declarationsCount(count); if ($s === 'typeDefinition') return SdkStrings.typeDefinitionsCount(count); if ($s === 'implementation') return SdkStrings.implementationsCount(count); return SdkStrings.definitionsCount(count); })();
}

