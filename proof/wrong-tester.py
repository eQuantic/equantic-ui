# Each wrong version of what a test keeps, written in place, built and run over the tester's tests.
import os,re,subprocess
find='held?.IsFor(handed) == true ? held : _claims.Find(loaded => loaded.IsFor(handed)) ?? held'
V={
'nothing-kept':[('MarkupHost.cs','            Loaded?.Building(component, position);\n','')],
'by-place-alone':[('LoadedData.cs',find,'held')],
'by-arguments-alone':[('LoadedData.cs',find,'_claims.Find(loaded => loaded.IsFor(handed))')],
'the-first-that-fits':[('LoadedData.cs',find,'_claims.Find(loaded => loaded.IsFor(handed)) ?? held')],
'the-last-that-fits':[('LoadedData.cs','_claims.Find(','_claims.FindLast(')],
'over-the-arguments':[('LoadedClaim.cs','if (_handed.IsSame(handed, field)) field','field')],
'no-manifest-is-read':[('ComponentFields.cs', 'var isDescribed = manifest.Crossing.Describes(component);', 'var isDescribed = false;')],
'all-that-crosses-is-handed':[('ComponentFields.cs', '[.. manifest.Handed.Among(fields, component), ..', '[.. manifest.Crossing.Among(fields, component), ..')],
'nothing-is-handed':[('ComponentFields.cs', '[.. manifest.Handed.Among(fields, component), ..', '[..')],
'nothing-is-handed-without-one':[('ComponentFields.cs', '.. undescribed.Where(field', '.. undescribed.Where(field => isDescribed).Where(field')],
'a-generic-by-its-closing':[('ComponentFields.cs','(type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName','type.FullName')],
'a-field-by-its-own-name':[('ComponentFields.cs','field.Name[0] == \'<\' && field.Name.LastIndexOf(\'>\') is var end and > 0 ? field.Name[1..end] : field.Name','field.Name')],
'what-it-makes-is-handed':[('ComponentFields.cs', 'held is not null && _undescribed.Contains(field)', 'held is null && _undescribed.Contains(field)')],
'what-is-set-is-made-inside':[('ComponentFields.cs', '&& !IsSettable(field) && !_taken', '&& !_taken')],
'what-a-constructor-takes-is-made-inside':[('ComponentFields.cs', '!IsSettable(field) && !_taken.Any(parameter => parameter.IsInstanceOfType(held))', '!IsSettable(field)')],
'a-service-is-data':[('ComponentFields.cs', 'type.IsInterface && !ContentShape.IsSystem(type)', 'false')],
'nets-interfaces-are-services':[('ComponentFields.cs', 'type.IsInterface && !ContentShape.IsSystem(type)', 'type.IsInterface')],
'read-when-it-loads':[('ServerDataRounds.cs','                    await load(component).ConfigureAwait(false);\n','                    if (component is UiComponent early) data?.Again(early);\n                    await load(component).ConfigureAwait(false);\n'),('LoadedData.cs','    private static Element RootOf','    public void Again(UiComponent component) => _met[component] = LoadedClaim.Of(component);\n\n    private static Element RootOf')],
'told-by-instance':[('HandedValues.cs','fields.Crosses(field) ? ContentText.Of(held) : held','held')],
'never-again-read':[('LoadedClaim.cs','        _handed.Settle();\n','')],
'only-as-it-settled':[('HandedValues.cs','AreSame(here.Told, there.Told) || (_settled.TryGetValue(field, out var settled) && AreSame(settled, there.Told))','AreSame(_settled.TryGetValue(field, out var settled) ? settled : here.Told, there.Told)')],
'an-argument-lands':[('LoadedClaim.cs','            if (_handed.Holds(field, told)) continue;\n','')],
'everything-lands':[('LoadedClaim.cs','if (told is string || !(value is ValueType ? Equals(_before[field], value) : ReferenceEquals(_before[field], value)))','if (true)')],
'only-data-lands':[('LoadedClaim.cs','if (told is string || !(value is ValueType ? Equals(_before[field], value) : ReferenceEquals(_before[field], value)))','if (told is string)')],
'the-list-itself-lands':[('LoadedClaim.cs','told is string ? ContentCopy.Of(value) : value','value')],
'the-list-itself-is-put':[('LoadedClaim.cs','isData ? ContentCopy.Of(value) : value','value')],
'a-shallow-copy':[('ContentCopy.cs','private static T Item<T>(T item) => (T)Of(item)!;','private static T Item<T>(T item) => item;')],
'an-object-is-text':[('ContentShape.cs', '&& (IsSystem(type) || IsMadeByTheSdk(type))', '&& false')],
'a-node-by-its-instance':[('ContentShape.cs', 'IsOpaque = !IsNode && !IsCollection', 'IsOpaque = IsNode || !IsCollection'), ('ContentShape.cs', '!type.IsValueType && (IsSystem', '(IsNode || !type.IsValueType) && (IsNode || IsSystem')],
'an-unread-value-throws':[('ContentText.cs','catch (Exception)','catch (Exception) when (value is null)')],
'the-type-of-a-value-says-nothing':[('ContentText.cs','_text.Append(value.GetType().FullName).Append(\'{\');','_text.Append(\'{\');')],
'once-is-twice':[('ContentText.cs','            if (!holder.IsValueType) _open.Remove(value);\n','')],
'the-key-says-nothing':[('HandedValues.cs',' && _key == other._key','')],
'the-type-says-nothing':[('HandedValues.cs','_type == other._type && ','')],
'asked-on-every-build':[('LoadedData.cs','if (!_answered.TryAdd(component, this) || ','if (')],
'another-root-has-it-too':[('LoadedData.cs',' || !ReferenceEquals(RootOf(position), _root)','')],
'one-that-left-answers':[('LoadedData.cs','positions.Count == 0 || ','')],
'only-the-first-place':[('LoadedData.cs','foreach (var position in positions) _held.AddOrUpdate(position, claim);','_held.AddOrUpdate(positions[0], claim);')],
'kept-though-it-never-settled':[('ServerDataRounds.cs','            if (!settled) _host.Loaded = null;\n','')],
'the-frameworks-fields':[('ComponentExpansionScope.cs',' || type == typeof(StatefulComponent)\n        || type == typeof(StatelessComponent)','')],
'an-items-handler-tells-it':[('ContentText.cs','            case Delegate:\n                return true;','            case Delegate:\n                return false;')],
'a-handler-is-handed':[('ComponentFields.cs','            .Where(field => !typeof(Delegate).IsAssignableFrom(field.FieldType)).ToList();','            .ToList();'),('ContentText.cs','            case Delegate:\n                return true;','            case Delegate:\n                return false;')],
'the-page-before-stays':[('../eQuantic.UI.Testing/ComponentTester.cs','            _host.Owner.UnmountAll();\n','')],
'a-key-in-content-has-no-text':[('ContentText.cs', 'return _nodes > 0 && WriteInstance(value);', 'return false;')],
'a-key-in-content-says-nothing':[('ContentText.cs', 'return _nodes > 0 && WriteInstance(value);', 'return _nodes > 0;')],
'all-a-component-makes-tells-it':[('ContentText.cs', 'fields.IsMadeInside(field, held) ? WriteOwn(held) : Write(held)', 'Write(held)')],
'nothing-a-component-makes-tells-it':[('ContentText.cs', 'fields.IsMadeInside(field, held) ? WriteOwn(held) : Write(held)', 'fields.IsMadeInside(field, held) || Write(held)')],
'a-component-by-its-type':[('ContentText.cs', 'foreach (var field in fields.Handed)', 'foreach (var field in fields.Handed.Take(0))')],
'what-every-node-holds-says-nothing':[('ContentText.cs', 'if (!WriteFields(component, ContentShape.Of(typeof(VisualNode)).Fields)) return false;', 'if (!WriteFields(component, [])) return false;')],
'what-it-was-handed-first':[('LoadedClaim.cs', '        if (!ReferenceEquals(given, Component)) _handed = HandedValues.Of(given);\n', '')],
'a-base-elsewhere-says-nothing':[('ComponentFields.cs', 'field => !isDescribed || field.DeclaringType!.Assembly != component.Assembly', 'field => !isDescribed')],
'a-base-elsewhere-makes-nothing':[('ComponentFields.cs', 'held is not null && _undescribed.Contains(field)', 'held is not null && _undescribed.Contains(field) && _crossing.All(_undescribed.Contains)')],
'a-service-set-is-none':[('ComponentFields.cs', '!IsCapability(field.FieldType) || IsSettable(field))]', '!IsCapability(field.FieldType))]')],
'a-pair-is-shared':[('ContentCopy.cs', '(ContentShape.IsSystem(type) && !type.IsGenericType)', 'ContentShape.IsSystem(type)')],
'csharps-own-list-is-shared':[('ContentCopy.cs', ' || type.Name.StartsWith("<>z__ReadOnly", StringComparison.Ordinal)', '')],
'a-read-only-list-is-shared':[('ContentCopy.cs', 'made == typeof(ReadOnlyCollection<>) || ', '')],
'a-read-only-dictionary-is-shared':[('ContentCopy.cs', 'private static ReadOnlyDictionary<TKey, TValue> Again<', 'private static ReadOnlyDictionary<TKey, TValue> Shared<')],
'an-array-of-items-is-shared':[('ContentCopy.cs', 'private static ImmutableArray<T> Again<', 'private static ImmutableArray<T> Shared<')],
'an-immutable-list-is-shared':[('ContentCopy.cs', 'private static ImmutableList<T> Again<', 'private static ImmutableList<T> Shared<')],
'an-immutable-dictionary-is-shared':[('ContentCopy.cs', 'private static ImmutableDictionary<TKey, TValue> Again<', 'private static ImmutableDictionary<TKey, TValue> Shared<')],
'a-collection-is-shared':[('ContentCopy.cs', 'private static Collection<T> Again<', 'private static Collection<T> Shared<')],
'a-comparer-is-lost':[('ContentCopy.cs', 'pair => Item(pair.Value), pairs.KeyComparer, pairs.ValueComparer)', 'pair => Item(pair.Value))')],
'a-comparer-inside-is-lost':[('ContentCopy.cs', 'new((IDictionary<TKey, TValue>)Of(pairs.GetType().GetProperty("Dictionary", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(pairs))!)', 'new(Filled(new Dictionary<TKey, TValue>(), pairs))')],
}

W='src/eQuantic.UI.Web/'
for name in ['the-type-of-a-value-says-nothing', 'once-is-twice', 'the-key-says-nothing', 'the-type-says-nothing', 'asked-on-every-build', 'another-root-has-it-too', 'one-that-left-answers', 'only-the-first-place', 'kept-though-it-never-settled', 'the-frameworks-fields', 'an-items-handler-tells-it', 'a-handler-is-handed', 'the-page-before-stays']:
    kept={}
    for f,a,b in V[name]:
        p=os.path.normpath(W+f); t=open(p,encoding='utf-8-sig').read(); kept.setdefault(p,open(p,'rb').read())
        assert t.count(a)>=1,(name,f,a[:80]); open(p,'w',encoding='utf-8').write(t.replace(a,b))
    r=subprocess.run(['dotnet','build','tests/eQuantic.UI.Testing.Tests','-v','q','-p:RunAnalyzers=false','-p:TreatWarningsAsErrors=false'],capture_output=True,text=True)
    if r.returncode: print('== wrong',name,'DOES NOT COMPILE',re.findall('error .*',r.stdout)[:1],flush=True)
    else:
        r=subprocess.run(['dotnet','test','tests/eQuantic.UI.Testing.Tests','--no-build','--filter','FullyQualifiedName~LoadedData'],capture_output=True,text=True).stdout
        failed=sorted({l.strip()[7:].split('(')[0].split(' [')[0].split('.')[-1] for l in r.splitlines() if l.startswith('  Failed ')})
        print('== wrong',name,f'fails {len(failed)}:',', '.join(failed)[:200] or 'NOTHING, IT SURVIVES',flush=True)
    for p,t in kept.items(): open(p,'wb').write(t)
