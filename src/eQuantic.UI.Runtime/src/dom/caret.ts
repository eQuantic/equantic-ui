/** The field that took the place of the one somebody was typing in has its caret and its selection, which an element out
 * of the page still answers (#2836). */
export function keepTheCaret(from: Element, to: Element): void {
  const left = from as HTMLInputElement | HTMLTextAreaElement;
  if (left.selectionStart === null || !('setSelectionRange' in to)) return;
  (to as HTMLInputElement | HTMLTextAreaElement).setSelectionRange(
    left.selectionStart,
    left.selectionEnd,
    left.selectionDirection ?? undefined,
  );
}
