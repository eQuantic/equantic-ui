// The gestures whose latency is measured, run inside the page so that no protocol round trip is part of the
// number. A gesture is a name that answers an action and a test; the time is from just before the action to
// the paint after the DOM first satisfies the test. The three apps are driven by these same names.
(() => {
  const q = (selector) => document.querySelector(selector);
  const text = (selector) => { const element = q(selector); return element ? element.textContent : null; };
  const firstId = (prefix) => { const element = q(`[id^="${prefix}"]`); return element ? element.id : null; };

  const setValue = (selector, value) => {
    const input = q(selector);
    Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(input, value);
    input.dispatchEvent(new Event('input', { bubbles: true }));
  };

  const checked = (selector) => {
    const element = q(selector);
    return element.getAttribute('aria-checked') ?? String(element.checked);
  };

  const gestures = {
    toggle: () => {
      const before = text('#item-1-status');
      return { action: () => q('#item-1-toggle').click(), test: () => text('#item-1-status') !== before };
    },
    filter: (i) => {
      const before = text('#count');
      return { action: () => setValue('#filter input', i % 2 === 0 ? 'item 0' : ''), test: () => text('#count') !== before };
    },
    sort: () => {
      const before = firstId('select-');
      return { action: () => q('#sort-name').click(), test: () => firstId('select-') !== before };
    },
    editOpen: () => ({ action: () => q('#cell-1-qty').click(), test: () => q('#edit-input input') !== null }),
    editType: (i) => ({ action: () => setValue('#edit-input input', i % 2 === 0 ? '11' : '22'), test: () => q('#edit-input input').value === (i % 2 === 0 ? '11' : '22') }),
    editSave: () => {
      const before = text('#cell-1-total');
      return { action: () => q('#edit-save').click(), test: () => text('#cell-1-total') !== before && q('#edit-input') === null };
    },
    routeGrid: () => ({ action: () => q('#nav-grid').click(), test: () => q('#grand-total') !== null }),
    routeHome: () => ({ action: () => q('#nav-home').click(), test: () => q('#count') !== null }),
    routeForm: () => ({ action: () => q('#nav-form').click(), test: () => q('#submit') !== null }),
    formFill: () => ({
      action: () => {
        setValue('#f-name input', 'Ada Lovelace');
        setValue('#f-email input', 'ada@example.com');
        setValue('#f-age input', '36');
        setValue('#f-city input', 'London');
        setValue('#f-country input', 'United Kingdom');
        setValue('#f-company input', 'Analytical Engines');
        setValue('#f-message input', 'A message that is long enough');
        if (checked('#f-terms') !== 'true') q('#f-terms').click();
      },
      test: () => q('#f-message input').value === 'A message that is long enough' && checked('#f-terms') === 'true',
    }),
    formMessage: (i) => ({ action: () => setValue('#f-message input', `Message number ${i} for the form`), test: () => q('#f-message input').value === `Message number ${i} for the form` }),
    formSubmit: () => {
      const before = text('#confirmation');
      return { action: () => q('#submit').click(), test: () => { const now = text('#confirmation'); return now !== null && now !== before; } };
    },
  };

  window.__bbRun = (name, argument, timeoutMs) => new Promise((resolve, reject) => {
    const { action, test } = gestures[name](argument);
    const started = performance.now();
    let finished = false;
    const observer = new MutationObserver(() => check());
    const timer = setTimeout(() => {
      if (finished) return;
      finished = true;
      observer.disconnect();
      reject(new Error(`${name} did not reach its result in ${timeoutMs} ms`));
    }, timeoutMs);

    const check = () => {
      if (finished || !test()) return;
      finished = true;
      observer.disconnect();
      clearTimeout(timer);
      requestAnimationFrame(() => requestAnimationFrame(() => resolve(performance.now() - started)));
    };

    observer.observe(document, { subtree: true, childList: true, characterData: true, attributes: true });
    action();
    check();
  });
})();
