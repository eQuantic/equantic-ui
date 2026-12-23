. "$GITHUB_WORKSPACE/proof/common.sh"
git apply "$GITHUB_WORKSPACE/proof/2731-test.patch" || exit 1
python3 "$GITHUB_WORKSPACE/proof/2731-defects.py" . || exit 1
built Server
F='FullyQualifiedName~ARequestBodyThatDoesNotArriveTests|FullyQualifiedName~ServerActionHardeningTests|FullyQualifiedName~ServerEventsTests'
for v in fixed main status-alone always-ended always-400 kestrel-alone always-large; do one $v Server "$F"; said $v Server; done
for i in $(seq 1 10); do one fixed Server 'FullyQualifiedName~ARequestBodyThatDoesNotArriveTests'; said fixed Server; done
