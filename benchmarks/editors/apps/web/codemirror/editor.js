// CodeMirror's page: its own basicSetup and Python's package, as its documentation writes the first example.
import { EditorView, basicSetup } from 'codemirror';
import { EditorSelection } from '@codemirror/state';
import { SearchQuery, replaceAll, search, setSearchQuery } from '@codemirror/search';
import { undo } from '@codemirror/commands';
import { python } from '@codemirror/lang-python';
import { text, type, wire } from '../page.js';

/** @param {import('@codemirror/state').Extension[]} extensions */
export function open(extensions) {
  const host = document.getElementById('editor');
  let view = new EditorView({
    doc: text,
    extensions: [
      basicSetup,
      python(),
      // The query of a replace is kept by this, which the search panel would add the first time it opened.
      search(),
      EditorView.theme({
        '&': { height: '100%', fontSize: `${type.size}px` },
        '.cm-scroller': { fontFamily: type.family, lineHeight: `${type.line}px`, overflow: 'auto' },
      }),
      ...extensions,
    ],
    parent: host,
  });
  const go = (number) => {
    const line = view.state.doc.line(number);
    view.dispatch({
      selection: EditorSelection.cursor(line.to),
      effects: EditorView.scrollIntoView(line.to, { y: 'center' }),
    });
    view.focus();
  };
  const middleLine = () => Math.floor(view.state.doc.lines / 2) + 1;
  view.focus();
  wire({
    middle: () => go(middleLine()),
    end: () => go(view.state.doc.lines),
    carets: () => {
      const first = middleLine();
      const carets = Array.from({ length: 100 }, (_, i) => EditorSelection.cursor(view.state.doc.line(first + i).from));
      view.dispatch({ selection: EditorSelection.create(carets, 99), scrollIntoView: true });
      view.focus();
    },
    replace: () => {
      view.dispatch({ effects: setSearchQuery.of(new SearchQuery({ search: 'value', replace: 'amount', caseSensitive: true, wholeWord: true })) });
      replaceAll(view);
    },
    undo: () => undo(view),
    close: () => {
      view.destroy();
      // The view holds the text, and the buttons hold the view.
      view = null;
    },
    lines: () => view.state.doc.toJSON(),
    caret: () => {
      const at = view.state.selection.main.head;
      const line = view.state.doc.lineAt(at);
      return [line.number - 1, at - line.from];
    },
    count: () => view.state.selection.ranges.length,
  });
}
