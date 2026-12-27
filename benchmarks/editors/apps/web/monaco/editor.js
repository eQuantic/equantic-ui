// Monaco's page. What it can do is what the module that imports this one registered: main.js takes the features the three
// editors share, defaults.js takes them all.
import * as monaco from 'monaco-editor/editor';
import { text, type, wire } from '../page.js';

/** @param {import('monaco-editor').editor.IStandaloneEditorConstructionOptions} options */
export function open(options) {
  const host = document.getElementById('editor');
  let editor = monaco.editor.create(host, {
    value: text,
    language: 'python',
    fontFamily: type.family,
    fontSize: type.size,
    lineHeight: type.line,
    ...options,
  });
  const go = (line) => {
    const model = editor.getModel();
    editor.setPosition({ lineNumber: line, column: model.getLineMaxColumn(line) });
    editor.revealLineInCenter(line);
    editor.focus();
  };
  const middleLine = () => Math.floor(editor.getModel().getLineCount() / 2) + 1;
  editor.focus();
  wire({
    middle: () => go(middleLine()),
    end: () => go(editor.getModel().getLineCount()),
    carets: () => {
      const first = middleLine();
      // The first of the list is the main one, and the main one is the last line's in the three.
      const lines = Array.from({ length: 100 }, (_, i) => first + 99 - i);
      // Setting the carets is no undo stop here, and an undo would take the end of what was typed before them too.
      editor.pushUndoStop();
      editor.setSelections(lines.map((line) => new monaco.Selection(line, 1, line, 1)));
      editor.revealLine(lines[0]);
      editor.focus();
    },
    replace: () => {
      const matches = editor.getModel().findMatches('value', false, false, true, monaco.editor.EditorOption
        ? editor.getOption(monaco.editor.EditorOption.wordSeparators) : null, false, Number.MAX_SAFE_INTEGER);
      editor.pushUndoStop();
      editor.executeEdits('replace', matches.map((match) => ({ range: match.range, text: 'amount' })));
      editor.pushUndoStop();
    },
    undo: () => editor.trigger('page', 'undo', null),
    close: () => {
      const model = editor.getModel();
      editor.dispose();
      model.dispose();
      host.replaceChildren();
      editor = null;
    },
    lines: () => editor.getModel().getLinesContent(),
    caret: () => {
      const at = editor.getPosition();
      return [at.lineNumber - 1, at.column - 1];
    },
    count: () => editor.getSelections().length,
  });
}

self.MonacoEnvironment = { getWorkerUrl: () => document.documentElement.dataset.worker };
