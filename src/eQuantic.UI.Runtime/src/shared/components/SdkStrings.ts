import { $UploadRefusalValue, CalendarNames, SortAnnouncements, UploadPolicy, ZoneAnnouncements } from "../runtime-exports";
import { toUpper as $eq$text$toUpper } from "../../utils/casing";
import { str as $eq$str } from "../../utils/culture";
import { asNumber as $eq$text$asNumber, format as $eq$text$format, stringFormat as $eq$text$stringFormat } from "../../utils/format";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { stringBuilder as $eq$text$stringBuilder } from "../../utils/string-builder";
import { indexOfChar as $eq$text$indexOfChar } from "../../utils/string-search";
import { join as $eq$text$join } from "../../utils/string-statics";
import { trimStart as $eq$text$trimStart } from "../../utils/white-space";

export class SdkStrings {
    static get dismiss(): string {
        return $eq$str('SdkResources', 'Dismiss');
    }

    static get cookieConsentTitle(): string {
        return $eq$str('SdkResources', 'CookieConsentTitle');
    }

    static get cookieConsentBody(): string {
        return $eq$str('SdkResources', 'CookieConsentBody');
    }

    static get acceptCookies(): string {
        return $eq$str('SdkResources', 'AcceptCookies');
    }

    static get rejectCookies(): string {
        return $eq$str('SdkResources', 'RejectCookies');
    }

    static get privacyPolicy(): string {
        return $eq$str('SdkResources', 'PrivacyPolicy');
    }

    static get remove(): string {
        return $eq$str('SdkResources', 'Remove');
    }

    static get searchPlaceholder(): string {
        return $eq$str('SdkResources', 'SearchPlaceholder');
    }

    static get clearSearch(): string {
        return $eq$str('SdkResources', 'ClearSearch');
    }

    static get codeEditor(): string {
        return $eq$str('SdkResources', 'CodeEditor');
    }

    static get previousChange(): string {
        return $eq$str('SdkResources', 'PreviousChange');
    }

    static get nextChange(): string {
        return $eq$str('SdkResources', 'NextChange');
    }

    static get showInline(): string {
        return $eq$str('SdkResources', 'ShowInline');
    }

    static get showSideBySide(): string {
        return $eq$str('SdkResources', 'ShowSideBySide');
    }

    static get diffOriginal(): string {
        return $eq$str('SdkResources', 'DiffOriginal');
    }

    static get diffModified(): string {
        return $eq$str('SdkResources', 'DiffModified');
    }

    static get find(): string {
        return $eq$str('SdkResources', 'Find');
    }

    static get previousMatch(): string {
        return $eq$str('SdkResources', 'PreviousMatch');
    }

    static get nextMatch(): string {
        return $eq$str('SdkResources', 'NextMatch');
    }

    static get closeFind(): string {
        return $eq$str('SdkResources', 'CloseFind');
    }

    static get matchCase(): string {
        return $eq$str('SdkResources', 'MatchCase');
    }

    static get wholeWord(): string {
        return $eq$str('SdkResources', 'WholeWord');
    }

    static get useRegex(): string {
        return $eq$str('SdkResources', 'UseRegex');
    }

    static get toggleReplace(): string {
        return $eq$str('SdkResources', 'ToggleReplace');
    }

    static get replace(): string {
        return $eq$str('SdkResources', 'Replace');
    }

    static get replaceAll(): string {
        return $eq$str('SdkResources', 'ReplaceAll');
    }

    static get noMatches(): string {
        return $eq$str('SdkResources', 'NoMatches');
    }

    static get goTo(): string {
        return $eq$str('SdkResources', 'GoTo');
    }

    static get goToStart(): string {
        return $eq$str('SdkResources', 'GoToStart');
    }

    static get noSymbols(): string {
        return $eq$str('SdkResources', 'NoSymbols');
    }

    static get noMatchingSymbols(): string {
        return $eq$str('SdkResources', 'NoMatchingSymbols');
    }

    static get noSymbolProvider(): string {
        return $eq$str('SdkResources', 'NoSymbolProvider');
    }

    static get readingSymbols(): string {
        return $eq$str('SdkResources', 'ReadingSymbols');
    }

    static get filterPlaces(): string {
        return $eq$str('SdkResources', 'FilterPlaces');
    }

    static get noMatchingPlaces(): string {
        return $eq$str('SdkResources', 'NoMatchingPlaces');
    }

    static get noDefinition(): string {
        return $eq$str('SdkResources', 'NoDefinition');
    }

    static get noDeclaration(): string {
        return $eq$str('SdkResources', 'NoDeclaration');
    }

    static get noTypeDefinition(): string {
        return $eq$str('SdkResources', 'NoTypeDefinition');
    }

    static get noImplementation(): string {
        return $eq$str('SdkResources', 'NoImplementation');
    }

    static get noReferences(): string {
        return $eq$str('SdkResources', 'NoReferences');
    }

    static get newName(): string {
        return $eq$str('SdkResources', 'NewName');
    }

    static get cannotRename(): string {
        return $eq$str('SdkResources', 'CannotRename');
    }

    static get showCodeActions(): string {
        return $eq$str('SdkResources', 'ShowCodeActions');
    }

    static get noCodeActions(): string {
        return $eq$str('SdkResources', 'NoCodeActions');
    }

    static get copyCode(): string {
        return $eq$str('SdkResources', 'CopyCode');
    }

    static get previousMonth(): string {
        return $eq$str('SdkResources', 'PreviousMonth');
    }

    static get nextMonth(): string {
        return $eq$str('SdkResources', 'NextMonth');
    }

    static get previousPage(): string {
        return $eq$str('SdkResources', 'PreviousPage');
    }

    static get nextPage(): string {
        return $eq$str('SdkResources', 'NextPage');
    }

    static get today(): string {
        return $eq$str('SdkResources', 'Today');
    }

    static get chooseDate(): string {
        return $eq$str('SdkResources', 'ChooseDate');
    }

    static get chooseTime(): string {
        return $eq$str('SdkResources', 'ChooseTime');
    }

    static get selectHint(): string {
        return $eq$str('SdkResources', 'SelectHint');
    }

    static get dateFormatHint(): string {
        return SdkStrings.hint(CalendarNames.shortDatePattern, SdkStrings.dateFormatLetters);
    }

    static get dateFormatLetters(): string {
        return $eq$str('SdkResources', 'DateFormatLetters');
    }

    static get spreadsheet(): string {
        return $eq$str('SdkResources', 'Spreadsheet');
    }

    static get formulaBar(): string {
        return $eq$str('SdkResources', 'FormulaBar');
    }

    static get nameBox(): string {
        return $eq$str('SdkResources', 'NameBox');
    }

    static get invalidReference(): string {
        return $eq$str('SdkResources', 'InvalidReference');
    }

    static get formulaProblemMisplaced(): string {
        return $eq$str('SdkResources', 'FormulaProblemMisplaced');
    }

    static get formulaProblemParentheses(): string {
        return $eq$str('SdkResources', 'FormulaProblemParentheses');
    }

    static get formulaProblemText(): string {
        return $eq$str('SdkResources', 'FormulaProblemText');
    }

    static get formulaProblemSize(): string {
        return $eq$str('SdkResources', 'FormulaProblemSize');
    }

    static get sheetTrue(): string {
        return $eq$str('SdkResources', 'SheetTrue');
    }

    static get sheetFalse(): string {
        return $eq$str('SdkResources', 'SheetFalse');
    }

    static get addToSelection(): string {
        return $eq$str('SdkResources', 'AddToSelection');
    }

    static get selectAllRows(): string {
        return $eq$str('SdkResources', 'SelectAllRows');
    }

    static get back(): string {
        return $eq$str('SdkResources', 'Back');
    }

    static get nothingSelected(): string {
        return $eq$str('SdkResources', 'NothingSelected');
    }

    static get showAsTable(): string {
        return $eq$str('SdkResources', 'ShowAsTable');
    }

    static get showAsChart(): string {
        return $eq$str('SdkResources', 'ShowAsChart');
    }

    static get uploadDropHere(): string {
        return $eq$str('SdkResources', 'UploadDropHere');
    }

    static get uploadDropOneHere(): string {
        return $eq$str('SdkResources', 'UploadDropOneHere');
    }

    static get uploadChooseFiles(): string {
        return $eq$str('SdkResources', 'UploadChooseFiles');
    }

    static get uploadChooseFile(): string {
        return $eq$str('SdkResources', 'UploadChooseFile');
    }

    static get treeLoading(): string {
        return $eq$str('SdkResources', 'TreeLoading');
    }

    static get treeLoadFailed(): string {
        return $eq$str('SdkResources', 'TreeLoadFailed');
    }

    static get treeItemName(): string {
        return $eq$str('SdkResources', 'TreeItemName');
    }

    static get tableColumns(): string {
        return $eq$str('SdkResources', 'TableColumns');
    }

    static get sorting(): SortAnnouncements {
        return new SortAnnouncements($eq$str('SdkResources', 'SortInstructions'), $eq$str('SdkResources', 'SortPickedUp'), $eq$str('SdkResources', 'SortMoved'), $eq$str('SdkResources', 'SortMovedInto'), $eq$str('SdkResources', 'SortRefused'), $eq$str('SdkResources', 'SortDropped'), $eq$str('SdkResources', 'SortDroppedInto'), $eq$str('SdkResources', 'SortCancelled'));
    }

    static get zones(): ZoneAnnouncements {
        return new ZoneAnnouncements($eq$str('SdkResources', 'ZoneInstructions'), $eq$str('SdkResources', 'ZonePickedUp'), $eq$str('SdkResources', 'ZoneMoved'), $eq$str('SdkResources', 'ZoneRefused'), $eq$str('SdkResources', 'ZoneDropped'), $eq$str('SdkResources', 'ZoneCancelled'));
    }

    static get uploadWaiting(): string {
        return $eq$str('SdkResources', 'UploadWaiting');
    }

    static get uploadPaused(): string {
        return $eq$str('SdkResources', 'UploadPaused');
    }

    static get uploadCompleted(): string {
        return $eq$str('SdkResources', 'UploadCompleted');
    }

    static get uploadCancelled(): string {
        return $eq$str('SdkResources', 'UploadCancelled');
    }

    static get uploadPause(): string {
        return $eq$str('SdkResources', 'UploadPause');
    }

    static get uploadResume(): string {
        return $eq$str('SdkResources', 'UploadResume');
    }

    static get uploadCancel(): string {
        return $eq$str('SdkResources', 'UploadCancel');
    }

    static lineNumbered(number: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'LineNumbered'), $eq$text$asNumber(number, 'int32'));
    }

    static unchangedLines(count: number) {
        return count === 1 ? $eq$str('SdkResources', 'UnchangedLine') : $eq$text$stringFormat($eq$str('SdkResources', 'UnchangedLines'), $eq$text$asNumber(count, 'int32'));
    }

    static hiddenLines(count: number) {
        return count === 1 ? $eq$str('SdkResources', 'HiddenLine') : $eq$text$stringFormat($eq$str('SdkResources', 'HiddenLines'), $eq$text$asNumber(count, 'int32'));
    }

    static matchPosition(index: string, count: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'MatchPosition'), index, count);
    }

    static goToLinePrompt(lines: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'GoToLinePrompt'), $eq$text$asNumber(lines, 'int32'));
    }

    static goToLineOrColumn(line: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'GoToLineOrColumn'), $eq$text$asNumber(line, 'int32'));
    }

    static goToColumnPrompt(line: number, columns: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'GoToColumnPrompt'), $eq$text$asNumber(line, 'int32'), $eq$text$asNumber(columns, 'int32'));
    }

    static goToPosition(line: number, column: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'GoToPosition'), $eq$text$asNumber(line, 'int32'), $eq$text$asNumber(column, 'int32'));
    }

    static symbolsCount(count: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'SymbolsCount'), $eq$text$asNumber(count, 'int32'));
    }

    static definitionsCount(count: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'DefinitionsCount'), $eq$text$asNumber(count, 'int32'));
    }

    static declarationsCount(count: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'DeclarationsCount'), $eq$text$asNumber(count, 'int32'));
    }

    static typeDefinitionsCount(count: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'TypeDefinitionsCount'), $eq$text$asNumber(count, 'int32'));
    }

    static implementationsCount(count: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'ImplementationsCount'), $eq$text$asNumber(count, 'int32'));
    }

    static referencesCount(count: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'ReferencesCount'), $eq$text$asNumber(count, 'int32'));
    }

    static noDefinitionFound(word: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'NoDefinitionFound'), word);
    }

    static noDeclarationFound(word: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'NoDeclarationFound'), word);
    }

    static noTypeDefinitionFound(word: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'NoTypeDefinitionFound'), word);
    }

    static noImplementationFound(word: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'NoImplementationFound'), word);
    }

    static noReferencesFound(word: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'NoReferencesFound'), word);
    }

    static foldLines(from: number, to: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'FoldLines'), $eq$text$asNumber(from, 'int32'), $eq$text$asNumber(to, 'int32'));
    }

    static unfoldLines(from: number, to: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UnfoldLines'), $eq$text$asNumber(from, 'int32'), $eq$text$asNumber(to, 'int32'));
    }

    static pageNumbered(page: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'PageNumbered'), $eq$text$asNumber(page, 'int32'));
    }

    static amountExpected(example: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'AmountExpected'), example);
    }

    static wholeNumberExpected(example: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'WholeNumberExpected'), example);
    }

    static valueBetween(least: string, most: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'ValueBetween'), least, most);
    }

    static valueAtLeast(least: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'ValueAtLeast'), least);
    }

    static valueAtMost(most: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'ValueAtMost'), most);
    }

    static namedWithAffixes(label: string, affixes: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'NamedWithAffixes'), label, affixes);
    }

    static valueWithUnit(number: string, unit: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'ValueWithUnit'), number, unit);
    }

    static hint(pattern: string, letters: string) {
        let day = letters.length > 0 ? letters[0] : 'D';
        let month = letters.length > 1 ? letters[1] : 'M';
        let year = letters.length > 2 ? letters[2] : 'Y';
        let hint = $eq$text$stringBuilder();
        let i = 0;
        while (i < pattern.length) {
            let letter = pattern[i];
            if (letter === '\'') {
                let close = $eq$text$indexOfChar(pattern, '\'', i + 1 | 0);
                if (close < 0) {
                    hint.append($eq$text$substring(pattern, i + 1 | 0));
                    break;
                }
                hint.append($eq$text$substring(pattern, i + 1 | 0, (close - i | 0) - 1 | 0));
                i = close + 1 | 0;
                continue;
            }
            let run = 1;
            while ((i + run | 0) < pattern.length && pattern[i + run | 0] === letter) run = run + 1 | 0;
            if (letter === 'd') hint.append(day).append(day); else if (letter === 'M') hint.append(month).append(month); else if (letter === 'y') hint.append(year).append(year).append(year).append(year); else hint.append($eq$text$substring(pattern, i, run));
            i = i + run | 0;
        }
        return hint.toString();
    }

    static rangeSize(rows: number, columns: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'RangeSize'), $eq$text$asNumber(rows, 'int32'), $eq$text$asNumber(columns, 'int32'));
    }

    static cellAnnouncement(address: string, text: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'CellAnnouncement'), address, text.length === 0 ? $eq$str('SdkResources', 'CellBlank') : text);
    }

    static rangeAnnouncement(address: string, rows: number, columns: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'RangeAnnouncement'), address, rows === 1 ? $eq$str('SdkResources', 'RangeOneRow') : $eq$text$stringFormat($eq$str('SdkResources', 'RangeRows'), $eq$text$asNumber(rows, 'int32')), columns === 1 ? $eq$str('SdkResources', 'RangeOneColumn') : $eq$text$stringFormat($eq$str('SdkResources', 'RangeColumns'), $eq$text$asNumber(columns, 'int32')));
    }

    static sum(value: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'StatusSum'), value);
    }

    static average(value: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'StatusAverage'), value);
    }

    static count(count: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'StatusCount'), $eq$text$asNumber(count, 'int32'));
    }

    static circularReference(address: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'StatusCircular'), address);
    }

    static selectRow(row: number) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'SelectRow'), $eq$text$asNumber(row, 'int32'));
    }

    static uploadAccepts(formats: string, size: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadAccepts'), formats, size);
    }

    static uploadAcceptsAny(size: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadAcceptsAny'), size);
    }

    static sortByColumn(column: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'SortByColumn'), column);
    }

    static resizeColumn(column: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'ResizeColumn'), column);
    }

    static uploadSending(sent: string, size: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadSending'), sent, size);
    }

    static uploadProgress(fileName: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadProgress'), fileName);
    }

    static uploadAnnounceCompleted(fileName: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadAnnounceCompleted'), fileName);
    }

    static uploadAnnounceFailed(fileName: string, reason: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadAnnounceFailed'), fileName, reason);
    }

    static uploadRefused(policy: UploadPolicy, refusal: $UploadRefusalValue) {
        return refusal === 'size' ? SdkStrings.uploadRefusedSize(SdkStrings.uploadSize(policy.maxSize)) : SdkStrings.uploadRefusedFormat(SdkStrings.uploadFormats(policy));
    }

    static uploadRefusedFormat(formats: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadRefusedFormat'), formats);
    }

    static uploadRefusedSize(size: string) {
        return $eq$text$stringFormat($eq$str('SdkResources', 'UploadRefusedSize'), size);
    }

    static uploadFormats(policy: UploadPolicy) {
        let formats: string[] = [];
        for (const filter of $eq$collections$sequenceWalk(policy.filters)) {
            for (const extension of filter.extensions) {
                let format = $eq$text$toUpper($eq$text$trimStart(extension, '.'), true);
                if (format.length > 0 && !formats.includes(format)) $eq$collections$listAdd(formats, format);
            }
        }
        return $eq$text$join(', ', formats);
    }

    static uploadSize(bytes: bigint) {
        if (bytes < 1024n) return $eq$text$plain(bytes) + ' B';
        let value = Number(bytes) / 1024.0;
        let unit = 'KB';
        if (value >= 1024) {
            value /= 1024;
            unit = 'MB';
        }
        if (value >= 1024) {
            value /= 1024;
            unit = 'GB';
        }
        return $eq$text$format(value, '0.#', undefined, undefined, 'double') + ' ' + unit;
    }
}

