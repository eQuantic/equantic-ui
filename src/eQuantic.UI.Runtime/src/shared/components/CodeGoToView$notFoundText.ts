import { CodeGoToNotFound } from "./CodeGoToNotFound";
import { SdkStrings } from "./SdkStrings";

export function CodeGoToView$notFoundText(nothing: CodeGoToNotFound) {
    let word = nothing.word;
    let named = word.length > 0;
    if (nothing.mode === 'references') return named ? SdkStrings.noReferencesFound(word) : SdkStrings.noReferences;
    return (() => { const $s = nothing.kind; if ($s === 'declaration') return named ? SdkStrings.noDeclarationFound(word) : SdkStrings.noDeclaration; if ($s === 'typeDefinition') return named ? SdkStrings.noTypeDefinitionFound(word) : SdkStrings.noTypeDefinition; if ($s === 'implementation') return named ? SdkStrings.noImplementationFound(word) : SdkStrings.noImplementation; return named ? SdkStrings.noDefinitionFound(word) : SdkStrings.noDefinition; })();
}

