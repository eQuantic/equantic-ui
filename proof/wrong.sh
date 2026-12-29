# wrong.sh <versions.json's name>
python3 "$GITHUB_WORKSPACE/proof/wrong.py" "$GITHUB_WORKSPACE/proof/$1" | tee "$GITHUB_WORKSPACE/out/said.txt"
exit 0
