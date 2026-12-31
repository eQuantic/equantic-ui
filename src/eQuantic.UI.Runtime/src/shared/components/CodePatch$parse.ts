import { CodePatch$gitHeaderPaths } from "./CodePatch$gitHeaderPaths";
import { CodePatch$header } from "./CodePatch$header";
import { CodePatch$pathOf } from "./CodePatch$pathOf";
import { CodePatch$readHunk } from "./CodePatch$readHunk";
import { CodePatchFile } from "./CodePatchFile";
import { CodePatchHunk } from "./CodePatchHunk";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";
import { replace as $eq$text$replace, startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { split as $eq$text$split } from "../../utils/string-split";

export function CodePatch$parse(text: string) {
    const close = () => {
        if (open && (hunks.length > 0 || binary || !(originalPath == null) || !(modifiedPath == null))) {
            let $n0: CodePatchFile; 
            $eq$collections$listAdd(files, ($n0 = new CodePatchFile(originalPath, modifiedPath, $eq$held(hunks, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodePatchHunk]')), $n0.binary = binary, $n0));
        }
        originalPath = null;
        modifiedPath = null;
        binary = false;
        hunks = [];
        open = false;
    };
    let lines = $eq$text$split($eq$text$replace(text, '\r\n', '\n', 'ordinal'), '\n');
    let files: CodePatchFile[] = [];
    let originalPath: string | null = null;
    let modifiedPath: string | null = null;
    let binary = false;
    let hunks: CodePatchHunk[] = [];
    let open = false;
    let i = 0;
    while (i < lines.length) {
        let line = lines[i];
        if ($eq$text$startsWith(line, 'diff --git ', 'ordinal')) {
            close();
            open = true;
            let [a, b] = CodePatch$gitHeaderPaths(line.slice('diff --git '.length));
            originalPath = a;
            modifiedPath = b;
            i = i + 1 | 0;
            continue;
        }
        if ($eq$text$startsWith(line, '--- ', 'ordinal') && (i + 1 | 0) < lines.length && $eq$text$startsWith(lines[i + 1 | 0], '+++ ', 'ordinal')) {
            if (!open || hunks.length > 0) close();
            open = true;
            originalPath = CodePatch$pathOf(line.slice(4));
            modifiedPath = CodePatch$pathOf(lines[i + 1 | 0].slice(4));
            i = i + 2 | 0;
            continue;
        }
        if ($eq$text$startsWith(line, 'rename from ', 'ordinal')) originalPath = line.slice('rename from '.length); else if ($eq$text$startsWith(line, 'rename to ', 'ordinal')) modifiedPath = line.slice('rename to '.length); else if ($eq$text$startsWith(line, 'Binary files ', 'ordinal')) binary = true; else { let header: any; if ($eq$text$startsWith(line, '@@ ', 'ordinal') && (header = CodePatch$header(line)) != null) {
            open = true;
            i = CodePatch$readHunk(lines, i + 1 | 0, header, line, hunks);
            continue;
        } }
        i = i + 1 | 0;
    }
    close();
    return files;
}

