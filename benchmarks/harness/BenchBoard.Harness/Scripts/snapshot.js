// Reads the app's DOM by id, the way every implementation exposes it, as lines in document order. A field
// is its input's value, a checkbox is its state, a container of other ids is skipped (its children say what
// it holds), and anything else is its text with the whitespace collapsed. Ids of the frameworks themselves
// (eq-*, blazor-*, components-*) are not part of the contract and are not read.
() => {
  const mine = (element) => element.id && element.id !== 'app' && !/^(eq-|blazor-|components-)/.test(element.id);
  const all = [...document.querySelectorAll('[id]')].filter(mine);
  const lines = [];
  for (const element of all) {
    const input = element.matches('input') ? element : element.querySelector('input');
    const role = element.getAttribute('role');
    if (input && input.type === 'checkbox') {
      lines.push(`${element.id}=${String(input.checked)}`);
    } else if (role === 'checkbox') {
      lines.push(`${element.id}=${element.getAttribute('aria-checked')}`);
    } else if (input) {
      lines.push(`${element.id}=${input.value}`);
    } else if (!all.some((other) => other !== element && element.contains(other))) {
      lines.push(`${element.id}=${element.textContent.replace(/\s+/g, ' ').trim()}`);
    }
  }
  return lines;
}
