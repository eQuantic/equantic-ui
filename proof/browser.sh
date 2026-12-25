# Chromium for tests/e2e.
(cd tests/e2e && npm ci > "$O/npm.txt" 2>&1 && npx playwright install --with-deps chromium > "$O/chromium.txt" 2>&1) || { echo "NO BROWSER"; tail -n 5 "$O/npm.txt"; tail -n 5 "$O/chromium.txt"; exit 1; }
