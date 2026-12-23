set -uo pipefail
W=$RUNNER_TEMP/w; mkdir -p "$W/nupkgs"; export NUGET_PACKAGES=$W/cache
gh run download 51395676734 -R eQuantic/equantic-ui -n packed -D "$W/nupkgs"; ls "$W/nupkgs" | wc -l
cd "$W"; dotnet new install nupkgs/eQuantic.UI.Templates.*.nupkg --debug:custom-hive "$W/hive" > /dev/null || exit 1
dotnet new equantic-app -n Gate -o Gate --shell "$SHAPE" --debug:custom-hive "$W/hive" > /dev/null || exit 1
cat > Gate/nuget.config <<XML
<configuration><packageSources><clear /><add key="packed" value="$W/nupkgs" /><add key="nuget.org" value="https://api.nuget.org/v3/index.json" /></packageSources>
<packageSourceMapping><packageSource key="packed"><package pattern="eQuantic.UI.*" /></packageSource><packageSource key="nuget.org"><package pattern="*" /></packageSource></packageSourceMapping></configuration>
XML
cd Gate; dotnet publish -c Release -o out > ../publish.txt 2>&1 || { tail -20 ../publish.txt; exit 1; }
echo "restored files with no read bit: $(find "$W/cache" -type f ! -perm -400 | wc -l), folders with a backslash in a name: $(find "$W/cache" -name '*\\*' | wc -l)"
(cd out && exec dotnet Gate.dll --urls http://localhost:5099 > ../../app.txt 2>&1) & app=$!
for i in $(seq 1 40); do curl -sf -o /dev/null http://localhost:5099/ && break; sleep 0.5; done
curl -s -o page.html -w 'GET / %{http_code} %{size_download} bytes\n' http://localhost:5099/
runtime=$(grep -oE '/_equantic/runtime/[0-9a-f]+/runtime\.js' page.html | head -1); curl -s -o runtime.js -w "GET $runtime %{http_code} %{size_download} bytes\n" "http://localhost:5099$runtime"
cat > drive.mjs <<'JS'
// Drives Chrome over its own protocol: opens the page, presses the first button of the app and reads the page again.
import { spawn } from 'node:child_process';
const chrome = spawn('google-chrome', ['--headless=new', '--no-sandbox', '--remote-debugging-port=9333', 'about:blank'], { stdio: 'ignore' });
let target; for (let i = 0; i < 60 && !target; i++) { await new Promise(r => setTimeout(r, 250)); target = await fetch('http://localhost:9333/json/list').then(r => r.json()).then(l => l.find(t => t.type === 'page')).catch(() => null); }
const ws = new WebSocket(target.webSocketDebuggerUrl); await new Promise(r => ws.onopen = r);
let id = 0; const waiting = new Map(), errors = [];
ws.onmessage = m => { const d = JSON.parse(m.data); if (d.id) waiting.get(d.id)(d.result); else if (d.method === 'Runtime.exceptionThrown') errors.push(d.params.exceptionDetails.exception?.description ?? d.params.exceptionDetails.text); else if (d.method === 'Runtime.consoleAPICalled' && d.params.type === 'error') errors.push(d.params.args.map(a => a.value ?? a.description).join(' ')); else if (d.method === 'Network.responseReceived' && d.params.response.status >= 400) errors.push(`${d.params.response.status} ${d.params.response.url}`); };
const call = (method, params = {}) => new Promise(r => { waiting.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
const read = async e => (await call('Runtime.evaluate', { expression: e, returnByValue: true })).result.value;
await call('Runtime.enable'); await call('Network.enable'); await call('Page.enable'); await call('Page.navigate', { url: 'http://localhost:5099/' });
await new Promise(r => setTimeout(r, 4000));
const before = await read('document.body.innerText'); const buttons = await read('[...document.querySelectorAll("button")].map(b => b.innerText.trim())');
await read('[...document.querySelectorAll("button")].find(b => /increment|add|count|\\+/i.test(b.innerText + (b.ariaLabel ?? "")))?.click()'); await new Promise(r => setTimeout(r, 800));
const after = await read('document.body.innerText');
console.log('buttons:', JSON.stringify(buttons)); console.log('before:', JSON.stringify(before.slice(0, 260))); console.log('after: ', JSON.stringify(after.slice(0, 260)));
console.log(before !== after ? 'ok   a press changed the page' : 'the press changed nothing'); console.log('errors:', JSON.stringify(errors)); chrome.kill(); process.exit(errors.length ? 1 : 0);
JS
node drive.mjs; echo "drive: exit $?"; kill $app; grep -ciE 'fail:|crit:|unhandled' "$W/app.txt"
