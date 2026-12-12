// Installed before the page's own scripts run. It finds the moment of the FIRST WORKING CLICK: it clicks the
// route's probe control every few milliseconds, and the click that works is the first one after which the
// probe's read-out differs from what the server rendered. A click that lands before the framework has wired
// its handlers does nothing, and is tried again. FCP and LCP are read from the browser's own observers.
(() => {
  const spec = __SPEC__;
  const bb = (window.__bb = { fcp: null, lcp: null, firstClick: null, clicks: 0 });

  try {
    new PerformanceObserver((list) => {
      for (const entry of list.getEntries()) if (entry.name === 'first-contentful-paint') bb.fcp = entry.startTime;
    }).observe({ type: 'paint', buffered: true });
  } catch (e) { /* the browser does not offer it */ }

  try {
    new PerformanceObserver((list) => {
      const entries = list.getEntries();
      bb.lcp = entries[entries.length - 1].startTime;
    }).observe({ type: 'largest-contentful-paint', buffered: true });
  } catch (e) { /* the browser does not offer it */ }

  const read = () => {
    const element = document.querySelector(spec.read);
    return element ? element.textContent : '';
  };

  let baseline = null;
  let clicked = false;

  const changed = () => {
    if (bb.firstClick === null && clicked && read() !== baseline) bb.firstClick = performance.now();
  };

  const watch = () => new MutationObserver(changed).observe(document, { subtree: true, childList: true, characterData: true, attributes: true });
  if (document.documentElement) watch();
  else document.addEventListener('readystatechange', watch, { once: true });

  const tick = () => {
    if (bb.firstClick !== null) return;
    changed();
    if (bb.firstClick === null) {
      const target = document.querySelector(spec.click);
      if (target) {
        if (baseline === null) baseline = read();
        target.click();
        bb.clicks++;
        clicked = true;
      }
      setTimeout(tick, spec.interval);
    }
  };

  setTimeout(tick, spec.interval);
})();
