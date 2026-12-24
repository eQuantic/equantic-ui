"""app-id.py <EqAppId.targets> <variant>: one wrong version of the app's id."""
import re, sys
p, v = sys.argv[1:]; s = open(p, encoding='utf-8').read()
def one(a, b):
    global s
    assert s.count(a) == 1, (v, s.count(a), a[:80]); s = s.replace(a, b)
if v == 'phones-left-out': one("<ApplicationId>$(_EqBundleId)</ApplicationId>", "")
elif v == 'dotnets-name-unread': one("""<_EqBundleId Condition="'$(_EqBundleId)' == ''">$(ApplicationId)</_EqBundleId>""", "")
elif v == 'a-library-too': one(""" AND ('$(OutputType)' == 'Exe' OR '$(OutputType)' == 'WinExe')""", "")
elif v == 'underscore-kept': one("'[^a-z0-9.]'", "'[^a-z0-9._]'")
elif v == 'hyphen-kept': one("'[^a-z0-9.]'", "'[^a-z0-9.-]'")
elif v == 'dots-kept': one("'[.]{2,}'", "'[.]{9,}'")
elif v == 'ends-kept': one(".Trim('.')", "")
elif v == 'no-letters-left': one("<_EqIdName Condition=\"'$(_EqIdName)' == ''\">app</_EqIdName>", "")
elif v == 'digit-first': one("(?=[0-9]|(abstract", "(?=(abstract")
elif v == 'javas-words': s, n = re.subn(r"\(\?=\[0-9\]\|\(abstract.*?while\)\(\[\.\]\|\$\)\)", "(?=[0-9])", s); assert n == 1
elif v == 'one-word-in-two': one("(?=[0-9]|(abstract", "([0-9]|(abstract"); one("while)([.]|$))'", "while)([.]|$))'"); one("'$1app'", "'$1app$2'")
elif v == 'begins-as-a-word': one("while)([.]|$))", "while))")
elif v == 'two-ids-taken': one("'$(EqBundleId)' != '' AND '$(_EqApplicationIdStated)' != ''", "'$(EqBundleId)' == '!'")
elif v == 'the-same-refused': one(" AND '$(EqBundleId)' != '$(_EqApplicationIdStated)'", "")
elif v == 'refused-late': one("BeforeTargets=\"CollectPackageReferences;PrepareForBuild\"", "BeforeTargets=\"PrepareForBuild\"")
elif v == 'unsaid': one("BeforeTargets=\"PrepareForBuild\" Condition=\"'$(_EqDefaultBundleId)' == 'true'\"", "BeforeTargets=\"PrepareForBuild\" Condition=\"'$(_EqDefaultBundleId)' == '!'\"")
elif v == 'said-always': one("BeforeTargets=\"PrepareForBuild\" Condition=\"'$(_EqDefaultBundleId)' == 'true'\"", "BeforeTargets=\"PrepareForBuild\"")
else: assert v == 'fix', v
open(p, 'w', encoding='utf-8').write(s)
