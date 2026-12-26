// Where the evaluate that mounts the table loses its answer: every stage it passes, against the moment the answer comes.
//   node stages.cjs <url> [times]    (from tests/e2e, whose Playwright it takes)
const { chromium, devices } = require(require.resolve('@playwright/test', { paths: [process.cwd()] }));
const [url, times = '5'] = process.argv.slice(2);
const mount = async (how) => {
  const say = (what) => console.log(`stage ${performance.now().toFixed(1)} ${what}`);
  const go = async () => {
    say('in');
    const load = (name) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, Box, BoxStyle, Anchored } = await import('@equantic/runtime');
    say('core');
    const [{ TableView }, { UniformTableSpans }, { Button }] = await Promise.all(['TableView', 'UniformTableSpans', 'Button'].map(load));
    say('modules');
    class Probe extends StatefulComponent {
      open = false;
      build() {
        const panel = new Box(new BoxStyle({ width: SizeValue.fixed(400), height: SizeValue.fixed(60) }), new Text('The panel'));
        const toggle = new Button(new Text('Open'), 'secondary', 'small', () => this.setState(() => (this.open = !this.open)));
        const cell = (row, column) => row === 1 && column === 4
          ? new Anchored(toggle, panel, 'bottomStart', null, 4, this.open) : new Text(`${row}:${column}`);
        return new TableView(new UniformTableSpans(20, 60), new UniformTableSpans(40, 200), cell,
          { width: SizeValue.fixed(900), height: SizeValue.fixed(400) });
      }
    }
    const host = document.createElement('div');
    host.id = 'table-probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 100px; width: 900px; z-index: 9; background: white;';
    document.body.appendChild(host);
    if (how !== 'no mount') new Probe().mount(host);
    say('mounted');
    queueMicrotask(() => say('a microtask later'));
    setTimeout(() => say('a task later'), 0);
  };
  if (how === 'held') return (window.held = go());
  return go();
};
(async () => {
  const browser = await chromium.launch();
  for (const how of ['as it is', 'held', 'no mount', 'settled first', 'no video']) {
    const got = {};
    for (let i = 0; i < Number(times); i++) {
      const context = await browser.newContext({ ...devices['Desktop Chrome'], ...(how === 'no video' ? {} : { recordVideo: { dir: 'stages-video' } }) });
      const page = await context.newPage(); const seen = [];
      page.on('console', (m) => seen.push(m.text())); page.on('pageerror', (e) => seen.push('PAGEERROR ' + e.message));
      await page.goto(url); await page.waitForFunction(() => '__EQ_HYDRATION__' in window);
      if (how === 'settled first') await page.waitForTimeout(800);
      const answer = await page.evaluate(mount, how).then(() => 'answered', () => 'LOST');
      seen.push('<<' + answer + '>>'); await page.waitForTimeout(300);
      got[answer] = (got[answer] || 0) + 1;
      if (i === 0 || answer === 'LOST') console.log(`  ${how} #${i}: ${seen.join(' | ').replace(/stage /g, '')}`);
      await context.close();
    }
    console.log(`== ${how}: ${JSON.stringify(got)}`);
  }
  await browser.close();
})();
