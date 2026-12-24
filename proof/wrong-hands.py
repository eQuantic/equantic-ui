versions={
 'main':[('HostHandRule.cs','HandIn(type) is not null;','HandIn(type) is not null && type is null;')],
 'navigator-alone':[('HostHandRule.cs','if (IsOfTheSdk(at) && !IsData(at)) return named;','if (at.Name == "Navigator") return named;')],
 'every-class':[('HostHandRule.cs','(!LeavesWorkOpen(type) && OnlyRead(type) && CanBeMade(type))','false')],
 'arrays-not-read':[('HostHandRule.cs','return HandIn(array.ElementType, seen, around);','return null;')],
 'bases-not-read':[('HostHandRule.cs','at is not null && !BoundaryShape.IsPlatform(at); at = at.BaseType)\n            if (IsOf','at is not null && !BoundaryShape.IsPlatform(at); at = null)\n            if (IsOf')],
 'members-of-the-apps-not-read':[('HostHandRule.cs','if (First(type.GetMembers()','if (seen.Count < 0 && First(type.GetMembers()')],
 'a-list-of-the-apps-not-read':[('HostHandRule.cs','return HandIn(type, seen, around);\n','return null;\n')],
 'ignored-is-written':[('../Shared/WireMember.cs','if (member.IsStatic || IsIgnored(member))','if (member.IsStatic)')],
 'a-service-is-a-hand':[('HydrationManifestGenerator.cs','if (!isPage || !component.Server.Contains((declaring, member))) Report','Report')],
 'methods-not-read':[('HostHandRule.cs','OnlyRead(type) && ','')],
 'made-not-asked':[('HostHandRule.cs',' && CanBeMade(type)','')],
 'an-identity-is-data':[('HostHandRule.cs','? properties.Any(property => property.SetMethod?.DeclaredAccessibility == Accessibility.Public)','? true')],
 'parameters-cross':[('HydrationManifestGenerator.cs','if (HostHandRule.IsHand(parameter.Type)) hands.Add(parameter.OriginalDefinition);\n                else ','')],
 'attribute-alone':[('ServerOnlyCode.cs','HostHandRule.IsServerOnly(method)\n        ||','HostHandRule.IsServerOnly(method)\n        || method.Name.Length == 0 &&')],
 'attribute-not-read':[('ServerOnlyCode.cs','HostHandRule.IsServerOnly(method)\n        || ','')],
 'an-override-not-read':[('ServerOnlyCode.cs','for (var at = method; at is not null; at = at.OverriddenMethod)','foreach (var at in new[] { method })')],
 'private-methods-not-read':[('ServerOnlyCode.cs','var server = Reached(marked);','var server = new HashSet<ISymbol>(marked, SymbolEqualityComparer.Default);')],
 'the-browsers-too':[('ServerOnlyCode.cs','if (server.Count > marked.Count)','if (server.Count < 0)')],
 'setters-not-read':[('ServerOnlyCode.cs','new[] { property.GetMethod, property.SetMethod }','new[] { property.GetMethod }')],
 'groups-not-read':[('ServerOnlyCode.cs','        IMethodReferenceOperation { Method: var target } => [target],\n','')],
 'computed-is-held':[('HostHandRule.cs',' property when property.IsStored(builtAs) => property.Type',' property => property.Type')],
 'settable-alone':[('HostHandRule.cs','when property.IsStored(builtAs)','when property.SetMethod is not null')],
 'the-servers-method-counts':[('HostHandRule.cs','&& !IsServerOnly(method) && (method','&& (method')],
 'abstract-is-a-hand':[('HostHandRule.cs','type.IsAbstract && type.GetMembers().Any(member => member.IsAbstract)','type.IsAbstract')],
 'protected-makes-nothing':[('HostHandRule.cs','\n                || (type.IsAbstract && constructor.DeclaredAccessibility == Accessibility.Protected))',')')],
 'constraints-not-read':[('HostHandRule.cs','return seen.Add(parameter) ? First(parameter.ConstraintTypes) : null;','return null;')],
 'unknown-base-falls':[('HostHandRule.cs','for (; type is not null && !BoundaryShape','for (; !BoundaryShape')],
 'maybe-is-always':[('HostHandRule.cs','IPropertySymbol { NullableAnnotation: NullableAnnotation.NotAnnotated } property','IPropertySymbol property')],
 'collections-not-read':[('HostHandRule.cs','return First(ArgumentsOf(named));','return null;')],
 'tuples-not-read':[('HostHandRule.cs','return First(named.TupleElements.Select(element => AlwaysHeld(element, named)));','return null;')],
 'r2-a-tuples-maybe-is-always':[('HostHandRule.cs','First(named.TupleElements.Select(element => AlwaysHeld(element, named)))','First(named.TupleElements.Select(element => element.Type))')],
 'r2-inside-a-dictionary-not-read':[('HostHandRule.cs','for (var at = type; at is not null; at = at.ContainingType)','for (var at = type; at is not null; at = null)')],
 'r2-one-of-a-kind':[('HostHandRule.cs',') >= 8;',') >= 1;')],
 'r2-explicit-not-read':[('ServerOnlyCode.cs','|| !method.ExplicitInterfaceImplementations.IsEmpty','')],
 'r2-constructors-not-read':[('ServerOnlyCode.cs','|| method.MethodKind is MethodKind.Constructor or MethodKind.StaticConstructor','')],
 'r2-inner-code-not-read':[('ServerOnlyCode.cs','.Concat(CodeOfNoMethod().SelectMany(Answering))','')],
 'r2-an-action-is-the-browsers':[('ServerOnlyCode.cs','"ServerActionAttribute" or "ServerAction"','"None"')],
 'nothing-said':[('HostHandUse.cs','if (hands.Count == 0) return stops;','return stops;')],
 'names-not-followed':[('HostHandUse.cs','if (names.TryGetValue(symbol, out var named)) return','if (names.TryGetValue(symbol, out var named) && named.Hand is null) return')],
 'names-of-names-not-followed':[('HostHandUse.cs','if (known.Count == names.Count && known.All(name => names.TryGetValue(name.Key, out var one) && one.IsApart == name.Value.IsApart))\n                return names;','if (known.Count >= names.Count)\n                return known;')],
 'r2-a-name-is-for-good':[('HostHandUse.cs','given.Where(name => name.Value.By.Count == (writes.TryGetValue(name.Key, out var written) ? written : 0))','given')],
 'r2-a-null-is-something':[('HostHandUse.cs','when !HandWrite.IsNothing(value) => declared.Symbol','=> declared.Symbol')],
 'r2-another-objects-is-its':[('HostHandUse.cs','IPropertyReferenceOperation { Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } }','IPropertyReferenceOperation { Instance: IInstanceReferenceOperation }'),('HostHandUse.cs','IFieldReferenceOperation { Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } }','IFieldReferenceOperation { Instance: IInstanceReferenceOperation }')],
 'writes-alone':[('HandTrail.cs','if (HandCall.Changes(call, null, held)) return apart ? null : call;','')],
 'arguments-not-read':[('HandTrail.cs','if (!apart && HandCall.Changes(argument, held)) return argument;','')],
 'members-not-read':[('HandTrail.cs','if (HandWrite.Of(member) is { } write) return apart ? null : write;','')],
 'elements-not-read':[('HandTrail.cs','if (HandWrite.Of(element) is { } put) return apart ? null : put;','')],
 'elements-hold-nothing':[('HandTrail.cs','if (!IsFollowed(element.Type)) return null;','return null;')],
 'any-read':[('HandTrail.cs','if (!IsFollowed(member.Type)) return null;','if (!IsFollowed(member.Type)) return member;')],
 'null-test-stops':[('HandTrail.cs','? Follow(instance, isNamed: false, apart) : null;','? null : null;')],
 'a-local-written-fills':[('HandTrail.cs','return isNamed ? null : parent is','return parent is')],
 'patterns-not-read':[('HandTrail.cs','return Named(test.Pattern, apart);','return null;')],
 'cases-not-read':[('HandTrail.cs','.OfType<IPatternCaseClauseOperation>()) Named(one.Pattern, apart);','.OfType<IPatternCaseClauseOperation>()) { }')],
 'arms-not-read':[('HandTrail.cs','foreach (var arm in choice.Arms) Named(arm.Pattern, apart);','')],
 'loops-not-read':[('HandTrail.cs','foreach (var local in loop.Locals) Named(local, apart: false, writtenBy: null);','')],
 'tuples-not-written':[('HandTrail.cs','case ITupleOperation tuple when HandWrite.IsAssigned(tuple):\n','')],
 'choices-stop':[('HandTrail.cs','case IConditionalOperation choice when choice.Condition != at:\n                    continue;','')],
 'coalesce-stops':[('HandTrail.cs','or ICoalesceOperation or ISwitch','or ISwitch')],
 'r2-events-not-read':[('HandWrite.cs','        IEventAssignmentOperation subscription when subscription.EventReference == place => subscription,\n','')],
 'r2-out-not-named':[('HandTrail.cs','                Given(local, apart: false);\n','                { }\n')],
 'r2-lambdas-not-named':[('HandTrail.cs','        NameParameters(call);\n        // An','        // An')],
 'r2-parts-not-named':[('HandTrail.cs','if (assignment is IDeconstructionAssignmentOperation)','if (assignment is null)')],
 'r2-a-list-of-a-query-is-the-components':[('HandTrail.cs','call.Type is not INamedTypeSymbol { IsReferenceType: true } named || BoundaryShape.IsPlatform(named);','call.Type is null;')],
 'r2-a-struct-is-the-components':[('HandTrail.cs','apart || !type.IsReferenceType, writtenBy','apart, writtenBy')],
 'r2-a-query-answers-nothing':[('HandTrail.cs','return (HostHandRule.IsHand(call.Type) ||','return (HostHandRule.IsHandItself(call.Type) ||')],
 'r2-every-answer-is-its-own':[('HandCall.cs','if (!BoundaryShape.IsPlatform(method.ContainingType)) return true;','return true;')],
 'r2-others-are-its-own':[('HandTrail.cs','if (HandCall.IsGivenOthers(call, receiver)) return false;','')],
 'r2-a-receiver-is-an-argument':[('HandCall.cs','call.TargetMethod.IsExtensionMethod && argument.Parameter?.Ordinal == 0;','call.TargetMethod.IsExtensionMethod && BoundaryShape.IsPlatform(call.TargetMethod.ContainingType) && argument.Parameter?.Ordinal == 0;')],
 'r2-foreach-changes':[('HandCall.cs','["CopyTo", "ForEach", "Deconstruct", "Wait"]','["CopyTo", "Deconstruct", "Wait"]')],
 'r2-copyto-changes':[('HandCall.cs','["CopyTo", "ForEach", "Deconstruct", "Wait"]','["ForEach", "Deconstruct", "Wait"]')],
 'r2-destinations-not-read':[('HandCall.cs','IsDestination(argument.Parameter)\n            || (','(')],
 'r2-data-is-strict':[('HandCall.cs','type is not null && !HostHandRule.NamesInItself(type, HostHandRule.HandIn(type));','false;')],
 'r2-hands-are-lax':[('HandCall.cs','type is not null && !HostHandRule.NamesInItself(type, HostHandRule.HandIn(type));','true;')],
 'r2-datas-names-not-read':[('HandCall.cs','return IsData(of) ? ChangesByName(call.TargetMethod, ChangingTheApps)','return IsData(of) ? false')],
 'r2-an-immutable-changes':[('HandCall.cs','!IsAQuery(method) && !IsOfAnImmutable(method.ContainingType)\n','!IsAQuery(method)\n')],
 'no-argument-reads':[('HandCall.cs','if (AnswerIsLeft(call)) return true;','')],
 'platform-by-void-alone':[('HandCall.cs','!Reading.Contains(method.Name)) || ChangesByName(method, ChangingThePlatforms));','!Reading.Contains(method.Name)));')],
 'a-list-that-holds-it-fills':[('HandCall.cs','IObjectCreationOperation made => !IsData(of) && made.Type is INamedTypeSymbol { IsRecord: false } type\n            && !BoundaryShape.IsPlatform(type) && !HostHandRule.IsOfTheSdk(type),','')],
 'r2-any-group-fills':[('HandTrail.cs','return !apart && HandCall.Changes(group.Method, held) ? group : null;','return group;')],
 'r3-a-query-may-change':[('HandCall.cs','        !IsAQuery(method) && !IsOfAn','        !IsOfAn')],
 'r3-a-verb-is-a-beginning':[('HandCall.cs','\n            && (name.Length == verb.Length || !char.IsLower(name[verb.Length])));',');')],
 'r3-set-is-the-platforms':[('HandCall.cs','["Take", "Append", "Replace"]','["Take", "Append", "Replace", "Set"]')],
 'r3-take-is-the-apps':[('HandCall.cs','["Set", "Reset", "Delete"]','["Set", "Reset", "Delete", "Take"]')],
 'r3-no-update':[('HandCall.cs','"GetOrAdd", "Update"]','"GetOrAdd"]')],
 'r3-no-take':[('HandCall.cs','["Take", "Append", "Replace"]','["Append", "Replace"]')],
 'r3-no-set':[('HandCall.cs','["Set", "Reset", "Delete"]','["Reset", "Delete"]')],
 'r3-inner-types-not-read':[('ServerOnlyCode.cs','node is TypeDeclarationSyntax || (','node == syntax || (')],
 'r3-partials-not-read':[('ServerOnlyCode.cs',".Concat(method.PartialImplementationPart?.SourceIn(_compilation) ?? [])",'')],
 'r3-a-record-fills':[('HandCall.cs','INamedTypeSymbol { IsRecord: false } type','INamedTypeSymbol type')],
 'r3-the-sdks-fills':[('HandCall.cs',' && !HostHandRule.IsOfTheSdk(type)','')],
 'r3-no-constructor-fills':[('HandCall.cs','IObjectCreationOperation made => !IsData(of) &&','IObjectCreationOperation made => argument is null &&')],
 'r3-an-extension-changes-its-others':[('HandCall.cs','{ IsStatic: true, IsExtensionMethod: false } method','{ IsStatic: true } method')],
 'r3-a-value-is-an-array':[('HandCall.cs','argument.Parameter?.OriginalDefinition.Type is not ITypeParameterSymbol && ','')],
 'r3-the-first-alone':[('HandCall.cs','argument.Parameter?.OriginalDefinition.Type is not ITypeParameterSymbol && ','argument.Parameter?.Ordinal == 0 && ')],
 'r3-every-lambda-inside':[('HandTrail.cs','HandCall.LambdasOf(call).SelectMany(function','call.Arguments.SelectMany(argument => argument.Value.DescendantsAndSelf()).OfType<IAnonymousFunctionOperation>().SelectMany(function')],
 'r3-kept-not-followed':[('HandTrail.cs','HostHandRule.IsHand(type)\n        || type is { IsReferenceType: true, SpecialType: not SpecialType.System_String, TypeKind: not (TypeKind.Delegate or TypeKind.TypeParameter) };','HostHandRule.IsHand(type);')],
 'r3-kept-not-followed-out-of-lists':[('HandTrail.cs',' || (BoundaryShape.IsPlatform(call.TargetMethod.ContainingType) && IsFollowed(call.Type))','')],
 'r3-anyones-answer-is-kept':[('HandTrail.cs','(BoundaryShape.IsPlatform(call.TargetMethod.ContainingType) && IsFollowed(call.Type))','IsFollowed(call.Type)')],
 'r3-statics-not-followed':[('HandTrail.cs','&& BoundaryShape.IsPlatform(method.ContainingType)) NameParameters(over);','&& BoundaryShape.IsPlatform(method.ContainingType)) { }')],
 'r3-select-not-followed':[('HandCall.cs','\n            || LambdasOf(call).Any(AnswersWhatItIsGiven);',';')],
 'r3-select-always-followed':[('HandCall.cs','\n            || LambdasOf(call).Any(AnswersWhatItIsGiven);','\n            || LambdasOf(call).Any();')],
 'r3-tuples-not-followed':[('HandCall.cs','            ITupleOperation tuple => tuple.Elements.Any(IsGiven),\n','')],
 'r3-members-not-followed':[('HandCall.cs','            IMemberReferenceOperation member => IsGiven(member.Instance),\n','')],
 'r3-one-write-alone':[('HostHandUse.cs','name.Value.By.Count == (writes.TryGetValue(name.Key, out var written) ? written : 0)','System.Math.Min(1, name.Value.By.Count) == (writes.TryGetValue(name.Key, out var written) ? written : 0)')],
 'r3-the-first-trail-says':[('HostHandUse.cs','given[name.Symbol] = (first, apart && name.IsApart, by);','given[name.Symbol] = (first, before.By is null ? name.IsApart : before.IsApart, by);')],
 'r3-siblings-grow':[('HostHandRule.cs','Grows(named, around) || !seen.Add(named)','(named.IsGenericType && seen.Count(one => SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, named.OriginalDefinition)) > 8) || !seen.Add(named)')],
}

# Each version: the generator alone built again and put beside the tests, which are built once. A version that no row tells from the right one is printed as SURVIVES.
import subprocess,shutil,os,sys,glob
G='src/eQuantic.UI.Generators'; out=os.environ['GITHUB_WORKSPACE']+'/out'
at='tests/eQuantic.UI.Web.Tests/bin/Debug/net10.0/eQuantic.UI.Generators.dll'
def build():
    r=subprocess.run(['dotnet','build',G,'--no-dependencies','--no-restore','-v','q','-nologo','-p:RunAnalyzers=false','-p:TreatWarningsAsErrors=false'],capture_output=True,text=True)
    if r.returncode: return False,r.stdout
    shutil.copy(f'{G}/bin/Debug/netstandard2.0/eQuantic.UI.Generators.dll',at); return True,''
def test():
    r=subprocess.run(['timeout','300','dotnet','test','tests/eQuantic.UI.Web.Tests','--no-build','--nologo','--filter','FullyQualifiedName~HostHandTests'],capture_output=True,text=True).stdout
    failed=sorted({l.strip().split('(')[0].replace('Failed eQuantic.UI.Web.Tests.HostHandTests.','') for l in r.splitlines() if l.startswith('  Failed ')})
    total=[l for l in r.splitlines() if 'Total:' in l]
    return failed,(total or [r[-200:].replace('\n',' ')])[-1].strip()[:90]
ok,why=build(); assert ok,why
print('none',test(),flush=True)
for name,edits in versions.items():
    if len(sys.argv)>1 and name not in sys.argv[1:]: continue
    paths={os.path.normpath(f'{G}/{f}') for f,_,_ in edits}; kept={p:open(p).read() for p in paths}; bad=''
    for f,a,b in edits:
        p=os.path.normpath(f'{G}/{f}'); t=open(p).read()
        if t.count(a)!=1: bad='BAD EDIT '+a[:60]
        open(p,'w').write(t.replace(a,b))
    if not bad:
        ok,why=build()
        if not ok: bad='DOES NOT COMPILE '+' '.join(l for l in why.splitlines() if 'error' in l)[:200]
    if bad: print(name,bad,flush=True)
    else:
        failed,total=test(); print(name,'SURVIVES' if not failed and 'Passed!' in total else 'fails',len(failed),failed[:4],'' if failed else total,flush=True)
    for p,t in kept.items(): open(p,'w').write(t)
ok,why=build(); assert ok,why
