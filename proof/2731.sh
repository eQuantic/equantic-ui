. "$GITHUB_WORKSPACE/proof/common.sh"
built Server
one none Server 'FullyQualifiedName~Tests'; cp "$O/Server-none.txt" "$O/whole.txt"; said none Server 40
python3 "$GITHUB_WORKSPACE/proof/2731-defects.py" . || exit 1
built Server
F='FullyQualifiedName~ARequestBodyThatDoesNotArriveTests|FullyQualifiedName~ServerActionHardeningTests|FullyQualifiedName~ServerEventsTests'
for v in fixed main status-alone always-ended always-400 kestrel-alone always-large; do one $v Server "$F"; said $v Server; done
