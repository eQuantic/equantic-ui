BASE=56cddf5bb
BRANCH=feat/selection-controls-chips-and-motion-as-the-theme-states-them
# The census removes the lines it no longer finds, and writes nothing else.
export EQ_UPDATE_CATALOG_LOOK=1
export EQ_UPDATE_STYLE_COVERAGE=1 EQ_UPDATE_ATOMIC_FIXTURE=1 EQ_DOCUMENT_BASE=$BASE EQ_DOCUMENT_BOUGHT="$(cat proof/bought.txt 2>/dev/null)"
GOLDENS="FullyQualifiedName~VariantMatrix|FullyQualifiedName~.CatalogLookTests|FullyQualifiedName~.SelectionControlGoldenTests."
PROJECTS="tests/eQuantic.UI.Web.Tests tests/eQuantic.UI.Native.Engine.Tests tests/eQuantic.UI.Server.Tests tests/eQuantic.UI.Email.Tests tests/eQuantic.UI.Conformance.Tests tests/eQuantic.UI.Testing.Tests samples/DefaultUIDashboard samples/PhotonDesktop"
suites() {
  unset EQ_UPDATE_STYLE_COVERAGE EQ_UPDATE_ATOMIC_FIXTURE EQ_UPDATE_CATALOG_LOOK; export EQ_RUNTIME_BASE=$BASE
  e2e() ( cd tests/e2e && npm ci && npx playwright install --with-deps chromium firefox webkit && npx playwright test )
  step e2e e2e
  # Outside the tree's own configuration: the page of the states on WebKit.
  cat > tests/e2e/webkit.config.ts <<'TSEOF'
import { devices } from '@playwright/test';
import base from './playwright.config';

export default { ...base, projects: [{ name: 'webkit', use: { ...devices['Desktop Safari'], deviceScaleFactor: 1 } }] };
TSEOF
  webkit() ( cd tests/e2e && npx playwright test -c webkit.config.ts control-states.spec.ts reduce-motion-transitions.spec.ts borders.spec.ts )
  step webkit webkit
  rm -f tests/e2e/webkit.config.ts
  grep -aE "passed|failed|flaky|Error:|✘|Expected|Received" "$o/webkit.log" | tail -30 | cut -c1-200 | tee -a "$o/summary.txt"
  grep -aE "passed|failed|flaky|Error:|✘" "$o/e2e.log" | tail -30 | cut -c1-200 | tee -a "$o/summary.txt"
  # The README's pictures are taken on the Mac, so their guard runs there.
  t Web "$F~eQuantic&$F!~ReadmeCaptures"
  # The whole of Native, Compiler and Conformance runs in the pull request's own CI. Here, what the four parts and the records touch.
  t Native.Engine "$F~Golden|$F~Coverage|$F~Focus|$F~State|$F~HostHand|$F~Selection|$F~Checkbox|$F~Radio|$F~Switch|$F~Slider|$F~Chip|$F~IconButton|$F~Census|$F~CatalogLook|$F~Border|$F~Cutout|$F~Motion|$F~Transition|$F~Hover|$F~Shape|$F~Hero|$F~Flight|$F~ClosedHierarchy|$F~FlutterParity|$F~LayoutTransparency|$F~Shader|$F~Emoji"
  t Email "$F~eQuantic"
  t Testing "$F~eQuantic"
  t Server "$F~EqJson|$F~ServerPayload|$F~Hydrat|$F~ServerAction|$F~ServedRuntimeBudget|$F~DocumentBudget|$F~ServerData|$F~FontServing|$F~Theme|$F~Shell|$F~ConsoleLayout"
  t Conformance "$F~Vocabulary|$F~Theme|$F~Style|$F~Transition|$F~Border|$F~Params|$F~Hero"
  # The side across from a gap, with the length read as it was: the three tests must fail, and the fix comes back.
  sheet=src/eQuantic.UI.Web/ThemeStylesheet.cs; cp "$sheet" "$o/sheet.kept"
  python3 - "$sheet" <<'PYEOF'
import sys
p=sys.argv[1]; s=open(p,encoding='utf-8').read()
a='"calc(var(--eq-cut-p) * (anchor-size(--eq-cut width) + 2 * var(--eq-cut-pad)))"'; assert s.count(a)==1
open(p,'w',encoding='utf-8').write(s.replace(a,'"var(--eq-cut-p) * (anchor-size(--eq-cut width) + 2 * var(--eq-cut-pad))"'))
PYEOF
  ( dotnet build samples/DefaultUIDashboard -v q && cd tests/e2e && npx playwright test borders.spec.ts -g "draws the side across" --project=chromium --retries=0 ) > "$o/without.log" 2>&1; say "without the cut's fix, exit $? (1 is the proof)"
  grep -aE "passed|failed|✘|Error:" "$o/without.log" | tail -8 | cut -c1-200 | tee -a "$o/summary.txt"
  cp "$o/sheet.kept" "$sheet"; rm -f "$o/sheet.kept"; git diff --quiet -- "$sheet" || say "the sheet did not come back"
  # The goldens both targets are held to, in the browser of this machine.
  cross() { dotnet build samples/DefaultUIDashboard -v q && dotnet run scripts/check-cross-target-goldens.cs -- --out "$o/cross-target"; }
  step cross cross
  grep -aE "glide|motion|FAIL|fail|differ|populated" "$o/cross.log" | tail -30 | cut -c1-200 | tee -a "$o/summary.txt"
}
