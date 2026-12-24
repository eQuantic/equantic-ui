# The hands of the host (#2771) after proof 41: the page that crosses, the contract's list, and the versions that only that list tells apart.
. "$GITHUB_WORKSPACE/proof/common.sh"
built Conformance Web
one now Conformance 'FullyQualifiedName~Hydration'; said now Conformance 20
one now Web 'FullyQualifiedName~HostHand|FullyQualifiedName~Hydration|FullyQualifiedName~ServerValue|FullyQualifiedName~Generator'; said now Web 30
python3 "$GITHUB_WORKSPACE/proof/wrong-hands.py" abstract-is-a-hand protected-makes-nothing unknown-base-falls nothing-said names-not-followed elements-hold-nothing r2-parts-not-named r2-every-answer-is-its-own r2-inside-a-dictionary-not-read r2-a-query-answers-nothing r3-an-extension-changes-its-others 2>&1 | tee "$O/wrong.txt"
exit 0
