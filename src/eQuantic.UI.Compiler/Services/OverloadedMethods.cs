using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A TYPE DECLARES A METHOD NAME ONCE, because a JavaScript class has one member per name.
///
/// <para>
/// C# tells overloads apart by their parameters, and eqc names a method by its name alone, so two
/// overloads reached the twin as one. Measured on every emitter, and silent on every one. A plain
/// class, a record and a static class wrote both, and JavaScript keeps the LAST: the twin of
/// <c>CodeDiffer.Compare(CodeDocument, CodeDocument)</c>, declared before its sibling over two lists
/// of lines, was never called, and a document reached the other body, which read its
/// <c>length</c>. A component's parser kept the FIRST and dropped the rest, so <c>Label("a")</c>
/// ran <c>Label(int)</c>'s body. TypeScript refuses the duplicate, but only where a twin is
/// type-checked, which is the runtime's own: an app's module is bundled unchecked, and the failure
/// waited for the browser.
/// </para>
///
/// <para>
/// A gap and not the target's shape, so an EQ1xxx: the bound tree says which overload each call
/// binds, and a twin could carry every overload under a name of its own, as it carries a
/// user-defined operator. Until something does, the build stops at the second declaration and
/// names the first.
/// </para>
///
/// <para>
/// The key is the one the emitters write: the lowered name, and whether the member is static. A
/// static and an instance method may share a name, since one lives on the class and the other on its
/// prototype, while <c>Foo</c> and <c>foo</c> may not. Every member of a static class is static, and
/// so is every member of an extension block, which lowers to a static of the class holding it.
/// </para>
///
/// <para>
/// The name is taken along the CHAIN too: <c>Derived extends Base</c> has one member per name, so a
/// derived <c>Format(int)</c> beside the base's <c>Format(string)</c> answered every call on both.
/// With a model, the bases declared in the source are walked, the runtime's own being EQ2011's to
/// hold, and an override is the method it overrides rather than a second one. A method that HIDES an
/// inherited member holds a name of its own on the twin (<see cref="TwinMethodName"/>, #563), so it
/// takes no other's: what is compared is the name each one holds there. Every other kind of member
/// takes its key along the chain as well (<see cref="CheckInheritedKeys"/>, #1173).
/// </para>
///
/// <para>
/// One DECLARATION is what a twin is written from: eqc does not merge a type's partial halves, one
/// file holding two being EQ2009, and across files every half after the first is dropped and
/// reported (<c>EmittedTwins.Divided</c>). So an overload in another half never reaches a twin to
/// collide in. When partial types merge, this walks every declaration of the symbol.
/// </para>
/// </summary>
internal static class OverloadedMethods
{
    /// <param name="type">The declaration whose module is being emitted.</param>
    /// <param name="sourcePath">Where it lives, for the error.</param>
    /// <param name="isComponent">Whether the declaration is a component's, whose <c>[ServerAction]</c> crosses
    /// as a stub of its name. A static class nested in it is a module of its own (#654), checked as one
    /// where discovery finds that it crosses, and never from its owner: checked from there too, it was
    /// refused twice, and a <c>[ServerOnly]</c> one, which no module holds, was refused at all.</param>
    /// <param name="model">The model of the declaration's tree, which walks its bases; without one only
    /// the declaration itself is checked.</param>
    public static List<CompilationError> Check(TypeDeclarationSyntax type, string sourcePath, bool isComponent,
        SemanticModel? model = null)
    {
        var errors = new List<CompilationError>();
        CheckOne(type, sourcePath, isComponent, model, errors);
        if (errors.Count == 0) CheckState(type, sourcePath, model, errors);
        if (errors.Count == 0) MembersOnOneName.Check(type, sourcePath, isComponent, model, errors);
        // An interface's module holds its statics alone (#2655), and what is left to check is what a type inherits: the
        // defaults, the sequences and the slots of the interfaces it extends, which each class that implements it holds.
        if (type is InterfaceDeclarationSyntax face && CodeGen.InterfaceStatics.AreWritten(face)) return errors;
        if (errors.Count == 0 && model is not null) CheckInherited(type, sourcePath, isComponent, model, errors);
        if (errors.Count == 0 && model is not null) CheckSequences(type, sourcePath, model, errors);
        if (errors.Count == 0 && model is not null) CheckHidingImplementations(type, sourcePath, model, errors);
        if (errors.Count == 0 && model is not null) CheckExplicitImplementations(type, sourcePath, model, errors);
        if (errors.Count == 0 && model is not null) CheckDefaults(type, sourcePath, isComponent, model, errors);
        if (errors.Count == 0 && model is not null) CheckInterfaceIndexers(type, sourcePath, model, errors);
        if (errors.Count == 0 && model is not null) CheckInheritedFields(type, sourcePath, model, errors);
        if (errors.Count == 0 && model is not null) CheckInheritedKeys(type, sourcePath, model, errors);
        return errors;
    }

    /// <summary>What holds a name on the twin, which says what can be renamed: a method, an indexer, an
    /// explicit implementation of an interface's indexer, or a member the twin holds on each instance.</summary>
    private enum Bearer { Method, Indexer, ExplicitIndexer, Member }

    /// <summary>A name the twin gives a member: whether it is static there, how a message shows the
    /// member, where it is declared, and what holds it.</summary>
    private readonly record struct Name(string Lowered, bool Static, string Shown, SyntaxToken At, Bearer Bearer);

    private static void CheckOne(TypeDeclarationSyntax type, string sourcePath, bool isComponent, SemanticModel? model,
        List<CompilationError> errors)
    {
        var allStatic = type.Modifiers.Any(SyntaxKind.StaticKeyword);
        var first = new Dictionary<(bool Static, string Lowered), Name>();
        foreach (var name in Names(type, allStatic, isComponent, model).OrderBy(name => name.At.SpanStart))
        {
            var key = (name.Static, name.Lowered);
            if (!first.TryGetValue(key, out var earlier))
            {
                first[key] = name;
                continue;
            }
            var position = name.At.GetLocation().GetLineSpan().StartLinePosition;
            var earlierLine = earlier.At.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message = Message(type.Identifier.ValueText, name, earlier, earlierLine),
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
        }
    }

    /// <summary>The refusal of two members on one name, naming both and the one the author can rename.</summary>
    private static string Message(string type, Name later, Name earlier, int earlierLine)
    {
        var lowered = $"`{(later.Static ? "static " : "")}{later.Lowered}{(later.Bearer == Bearer.Member ? "" : "()")}`";
        var both = $"'{type}.{later.Shown}' lowers to {lowered}, and so does '{earlier.Shown}' (line {earlierLine}). ";
        Name? Held(Bearer bearer) => later.Bearer == bearer ? later : earlier.Bearer == bearer ? earlier : null;
        if (Held(Bearer.Member) is { } member)
            return both + $"The twin holds '{member.Shown}' on each instance, over the indexer's `{member.Lowered}` "
                + $"method, so every access to the indexer would reach '{member.Shown}' instead. Rename '{member.Shown}'.";
        if (Held(Bearer.Method) is { } method && (later.Bearer != Bearer.Method || earlier.Bearer != Bearer.Method))
            return both + "A JavaScript class has one member per name, so every access to the indexer would reach the "
                + $"method, or every call to the method the indexer. Rename '{method.Shown}'.";
        if (Held(Bearer.ExplicitIndexer) is not null)
            return both + "An explicit implementation answers its interface through the twin's "
                + $"`{later.Lowered}`, and a JavaScript class has one member per name, so one of them would answer the "
                + "other's accesses. Implement one of them implicitly, or keep one indexer.";
        return both + "C# tells overloads apart by their parameters, and a JavaScript class has one member per name, so "
            + "the twin would keep one of them and every call would reach it. Give each its own name, or keep one indexer.";
    }

    /// <summary>
    /// The names a type's twin gives its methods and its indexers, with whether each is static there,
    /// how a message shows it, where it is declared, and what holds it. An indexer takes two: its getter
    /// is the twin's <c>item</c> and its setter its <c>setItem</c> (#427), unless it is the type's own
    /// beside an explicit implementation of an interface's indexer, which holds those
    /// (<see cref="Indexer.NamesOf(IPropertySymbol)"/>). So a second indexer, or a method named
    /// <c>Item</c> or <c>SetItem</c> beside one, would land on the same member, and so would any member
    /// the twin holds on each instance under those names: a field, a property, an event, a primary
    /// constructor's parameter. Each shadowed the indexer's method, so an access reached the member
    /// (<c>class Box(int item)</c> answered the text of the function).
    /// </summary>
    private static IEnumerable<Name> Names(TypeDeclarationSyntax type, bool allStatic, bool isComponent, SemanticModel? model)
    {
        // Each by the name it holds on the twin: one that hides an inherited member holds its own (#563).
        foreach (var (method, isStatic) in Methods(type, allStatic, isComponent, model))
            yield return new(TwinMethodName.Of(method, model?.SyntaxTree == method.SyntaxTree ? model : null), isStatic,
                Signature(method), method.Identifier, Bearer.Method);

        var taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (var indexer in type.TwinMembers().OfType<IndexerDeclarationSyntax>())
        {
            var (get, set) = Indexer.NamesOf(indexer, model);
            var bearer = indexer.ExplicitInterfaceSpecifier is null ? Bearer.Indexer : Bearer.ExplicitIndexer;
            var keys = string.Join(", ", indexer.ParameterList.Parameters.Select(parameter => parameter.Type?.ValueText() ?? parameter.Identifier.ValueText));
            var shown = indexer.ExplicitInterfaceSpecifier is { } face ? $"{face.Name}.this[{keys}]" : $"this[{keys}]";
            if (indexer.ExpressionBody is not null
                || indexer.AccessorList?.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration)) == true)
            {
                taken.Add(get);
                yield return new(get, false, shown, indexer.ThisKeyword, bearer);
            }
            if (indexer.AccessorList?.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration)
                    || accessor.IsKind(SyntaxKind.InitAccessorDeclaration)) == true)
            {
                taken.Add(set);
                yield return new(set, false, shown + "'s setter", indexer.ThisKeyword, bearer);
            }
        }
        if (taken.Count == 0 || allStatic) yield break;

        foreach (var (name, shown, at) in HeldOnEachInstance(type, model))
            if (taken.Contains(name.ToCamelCase()))
                yield return new(name.ToCamelCase(), false, shown, at, Bearer.Member);
    }

    /// <summary>
    /// A record's or a struct's instance members that land on one name on its twin. The twin holds the
    /// state of each instance as properties of its own, and its methods and computed properties on its
    /// prototype, one member per name, while C# tells names apart by case: a positional <c>X</c> beside a
    /// field <c>x</c>, a primary constructor's <c>x</c> captured beside a property <c>X</c>, the private
    /// field <c>celsius</c> beside <c>Celsius =&gt; celsius</c>. Two states shared one slot
    /// (<c>struct S(int x) { public int X { get; } = x * 2; }</c> answered "6|6" for "3|6"), and a state
    /// beside an accessor or a method of its name was written over it by the constructor, which threw
    /// at <c>new</c>. A member the body declares under a positional parameter's own name is that
    /// parameter's property (#546), one member, and two methods of one name are overloads, which
    /// <see cref="CheckOne"/> judges. A plain class's field moves out of the way of a member of its name
    /// (#396), and every other pair, a class's, a component's and a static's, is
    /// <see cref="MembersOnOneName"/>' to judge.
    /// </summary>
    private static void CheckState(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model, List<CompilationError> errors)
    {
        if (CheckPrimaryParameters(type, sourcePath, errors)) return;
        if (type is ClassDeclarationSyntax)
        {
            CheckHeldParameters(type, sourcePath, model, errors);
            return;
        }
        if (type is not (RecordDeclarationSyntax or StructDeclarationSyntax)) return;
        var instance = HeldOnEachInstance(type, model)
            .Concat(type.Members.OfType<MethodDeclarationSyntax>()
                .Where(method => !method.Modifiers.Any(SyntaxKind.StaticKeyword) && TakesAName(method, isComponent: false, model))
                .Select(method => (Name: method.Identifier.ValueText, Shown: Signature(method), At: method.Identifier)));
        var first = new Dictionary<string, (string Name, string Shown, SyntaxToken At)>(StringComparer.Ordinal);
        foreach (var member in instance.OrderBy(member => member.At.SpanStart))
        {
            var lowered = member.Name.ToCamelCase();
            if (!first.TryGetValue(lowered, out var earlier))
            {
                first[lowered] = member;
                continue;
            }
            if (earlier.Name == member.Name) continue;
            var position = member.At.GetLocation().GetLineSpan().StartLinePosition;
            var earlierLine = earlier.At.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message = $"'{type.Identifier.ValueText}.{member.Shown}' lowers to `{lowered}`, and so does '{earlier.Shown}' "
                    + $"(line {earlierLine}). The twin of a record or a struct holds its state on each instance and its methods "
                    + "and computed properties on its prototype, one member per name, so the two would share one value, or "
                    + $"the constructor would write one over the other. Rename one of them (a private field `_{lowered}`, "
                    + "or a primary constructor's parameter by what it holds).",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
            return;
        }
    }

    /// <summary>
    /// Two parameters of a primary constructor that land on one name (`x` beside `X`): the twin's
    /// constructor names each one camelCased, as the member a record makes of it, and a JavaScript
    /// function refuses two parameters of one name, so the module did not load, whether a member read
    /// them or not (found by Copilot's review of #621). A class's, a record's and a struct's alike.
    /// </summary>
    private static bool CheckPrimaryParameters(TypeDeclarationSyntax type, string sourcePath, List<CompilationError> errors)
    {
        if (type.ParameterList is not { Parameters.Count: > 1 } list) return false;
        var first = new Dictionary<string, ParameterSyntax>(StringComparer.Ordinal);
        foreach (var parameter in list.Parameters)
        {
            var lowered = CodeGen.TwinConstructor.ParameterName(parameter, primary: true);
            if (!first.TryGetValue(lowered, out var earlier))
            {
                first[lowered] = parameter;
                continue;
            }
            var position = parameter.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message = $"'{type.Identifier.ValueText}({parameter.Identifier.ValueText})' lowers to `{lowered}`, and so does "
                    + $"'{type.Identifier.ValueText}({earlier.Identifier.ValueText})'. The twin's constructor names a primary "
                    + "constructor's parameters camelCased, and a function cannot take two parameters of one name. Rename one "
                    + "of them by what it holds.",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
            return true;
        }
        return false;
    }

    /// <summary>
    /// A class's primary constructor parameter that a member reads, which the twin holds on each
    /// instance under its camelCased name as a struct's (#583), beside a member that lands on the same
    /// name: `class Greeter(string name) { public string Name => name.ToUpper(); }` held "ada" where the
    /// getter `name` stands, and the instance's own value hid the getter, so `Name` answered "ada" where
    /// C# answers "ADA". A class's members among themselves are <see cref="MembersOnOneName"/>' to judge.
    /// </summary>
    private static void CheckHeldParameters(TypeDeclarationSyntax type, string sourcePath, SemanticModel? model,
        List<CompilationError> errors)
    {
        if (type.ParameterList is null) return;
        var held = type.ParameterList.Parameters.Where(parameter => type.HoldsParameter(parameter, model)).ToList();
        if (held.Count == 0) return;
        var members = HeldOnEachInstance(type, model).Where(member => member.At.Parent is not ParameterSyntax)
            .Concat(type.Members.OfType<MethodDeclarationSyntax>()
                .Where(method => !method.Modifiers.Any(SyntaxKind.StaticKeyword) && TakesAName(method, isComponent: false, model))
                .Select(method => (Name: method.Identifier.ValueText, Shown: Signature(method), At: method.Identifier)))
            .ToList();
        foreach (var parameter in held)
        {
            var name = parameter.Identifier.ValueText;
            var lowered = name.ToCamelCase();
            // One held in a slot of its own, beside an inherited member of its name, meets no member.
            if (parameter.HeldSlot(model) != lowered) continue;
            if (members.FirstOrDefault(member => member.Name != name && member.Name.ToCamelCase() == lowered) is not { Name: not null } other)
                continue;
            var position = parameter.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            var otherLine = other.At.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message = $"'{type.Identifier.ValueText}({name})' lowers to `{lowered}`, and so does '{other.Shown}' (line {otherLine}). "
                    + "A member reads the primary constructor's parameter, so the twin holds it on each instance under that "
                    + "name, where the member of the same name stands, and one would hide the other. Rename the parameter by "
                    + $"what it holds, or hold it in a field of your own (`private readonly {parameter.Type} _{lowered} = {name};`).",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
            return;
        }
    }

    /// <summary>The members besides its methods a twin holds on each instance, by their C# names: its
    /// fields, properties and events, and a primary constructor's parameters the instance holds
    /// (<see cref="TypeDeclarationExtensions.HoldsParameter"/>: a record's, its properties, and any other
    /// type's a member reads).</summary>
    private static IEnumerable<(string Name, string Shown, SyntaxToken At)> HeldOnEachInstance(TypeDeclarationSyntax type,
        SemanticModel? model)
    {
        foreach (var parameter in type.ParameterList?.Parameters ?? default)
            if (type.HoldsParameter(parameter, model) && parameter.HeldSlot(model) == TwinName.Of(parameter.Identifier.ValueText))
                yield return (parameter.Identifier.ValueText, $"{type.Identifier.ValueText}({parameter.Identifier.ValueText})", parameter.Identifier);
        foreach (var member in type.TwinMembers())
        {
            if (member.Modifiers.Any(SyntaxKind.StaticKeyword) || member.Modifiers.Any(SyntaxKind.ConstKeyword)) continue;
            switch (member)
            {
                case PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: null } property:
                    yield return (property.Identifier.ValueText, property.Identifier.ValueText, property.Identifier);
                    break;
                case EventDeclarationSyntax { ExplicitInterfaceSpecifier: null } handler:
                    yield return (handler.Identifier.ValueText, handler.Identifier.ValueText, handler.Identifier);
                    break;
                case BaseFieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables)
                        yield return (variable.Identifier.ValueText, variable.Identifier.ValueText, variable.Identifier);
                    break;
            }
        }
    }

    /// <summary>
    /// A type that implements an interface's indexer explicitly, which every access through an
    /// interface reaches as the twin's <c>item</c>, and answers ANOTHER interface's indexer with an
    /// indexer of its own or with a default it takes: an access through that interface reaches
    /// <c>item</c> too, so one of the two would answer the other's accesses. Refused, as a name the twin
    /// cannot hold twice is.
    /// </summary>
    private static void CheckInterfaceIndexers(TypeDeclarationSyntax type, string sourcePath, SemanticModel model,
        List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        if (declared.GetMembers().OfType<IPropertySymbol>()
                .FirstOrDefault(member => member.IsIndexer && !member.ExplicitInterfaceImplementations.IsEmpty) is not { } held)
            return;
        foreach (var contract in declared.AllInterfaces.SelectMany(face => face.GetMembers().OfType<IPropertySymbol>())
                     .Where(member => member.IsIndexer))
        {
            if (declared.FindImplementationForInterfaceMember(contract) is not IPropertySymbol answer
                || !answer.ExplicitInterfaceImplementations.IsEmpty)
                continue;
            var what = answer.ContainingType.TypeKind == TypeKind.Interface
                ? $"the default '{answer.ContainingType.Name}.this[]', which it takes"
                : $"'{declared.Name}.this[]', which answers '{contract.ContainingType.Name}.this[]'";
            var position = type.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message = $"'{declared.Name}' implements '{Shown(held)}' explicitly, which an access through its interface "
                    + $"reaches as the twin's `{Indexer.Get}()`, and so does {what}: every access through an interface "
                    + $"reaches `{Indexer.Get}()`, so one of them would answer the other's. Answer both interfaces with "
                    + "one indexer, or implement one of them implicitly.",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
            return;
        }
    }

    /// <summary>
    /// Defaults the type takes from its interfaces (#414) that share a name with anything else along
    /// its twin's chain. The twin of the class that first takes a default holds it as a member of its
    /// own, one per name like any other, while C# reaches it only through its interface, so a second
    /// member on its name answers in its place, or loses to it. In one class that is two defaults from
    /// different interfaces, or a default and a member the class declares. Along the chain (found in
    /// review, #418) it is a member a derived class declares on the name of a default its base takes,
    /// which shadowed the default for every call through the interface; a default on the name of a
    /// member a base declares; and two defaults of different interface members, one taken by a base
    /// and one by the derived class. The chain is the bases the source declares, as it is for
    /// <see cref="CheckInherited"/>, the runtime's own being EQ2011's. What the language itself picks
    /// is not a clash: a derived class's default for the SAME interface member, more specific than its
    /// base's, and a member that implements the default's interface member because the derived class
    /// lists the interface again. A default, or a private helper copied with one, on a name the twin
    /// holds itself is refused as a member of the class would be (<see cref="MembersOnOneName.ADefaultOn"/>,
    /// #1146): a default <c>Constructor()</c> was a second constructor, and the module did not parse.
    /// </summary>
    private static void CheckDefaults(TypeDeclarationSyntax type, string sourcePath, bool isComponent, SemanticModel model,
        List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared)
            return;
        var position = type.Identifier.GetLocation().GetLineSpan().StartLinePosition;
        void Refuse(string message) => errors.Add(new CompilationError
        {
            Code = "EQ1007",
            Message = message,
            SourcePath = sourcePath,
            Line = position.Line + 1,
            Column = position.Character + 1,
        });

        // What the bases' twins hold, the nearest base first: the members each declares, and what
        // each takes from its interfaces.
        var inherited = new Dictionary<string, Holder>();
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        for (var current = declared.BaseType;
             current is { DeclaringSyntaxReferences.Length: > 0 } && seen.Add(current);
             current = current.BaseType)
        {
            foreach (var member in InstanceMembers(current))
                inherited.TryAdd(Lowered(member), new Holder($"'{current.Name}.{Shown(member)}', which it inherits", FromInterface: false, Contract: null));
            foreach (var parameter in PrimaryParameters(current))
                inherited.TryAdd(parameter.ToCamelCase(),
                    new Holder($"'{current.Name}({parameter})', a primary constructor's parameter it inherits as a field", FromInterface: false, Contract: null));
            foreach (var (implementation, _, contract) in DefaultInterfaceMembers.Of(current, model.Compilation))
            {
                var owner = contract is null
                    ? $"{Owner(implementation)}, which it inherits from '{current.Name}' with the defaults that call it"
                    : $"the default {Owner(implementation)}, which it inherits from '{current.Name}'";
                foreach (var name in Claimed(implementation))
                    inherited.TryAdd(name, new Holder(owner, FromInterface: true, contract));
            }
        }

        var taken = new Dictionary<string, string>();
        foreach (var member in InstanceMembers(declared))
        {
            var name = Lowered(member);
            taken.TryAdd(name, $"'{declared.Name}.{Shown(member)}'");
            // On the name of what a base takes from an interface, the member answers the interface's
            // calls in its place, unless it IS what the interface reaches for this class.
            if (!inherited.TryGetValue(name, out var holder) || !holder.FromInterface
                || (holder.Contract is { } contract
                    && SymbolEqualityComparer.Default.Equals(declared.FindImplementationForInterfaceMember(contract), member)))
                continue;
            Refuse($"'{declared.Name}.{Shown(member)}' lowers to `{name}`, and so does {holder.Owner}. C# reaches "
                + "that member only through its interface, and a JavaScript class chain has one member per name, so "
                + $"'{declared.Name}.{Shown(member)}' would answer the interface's calls in its place. Give it its own name.");
        }

        // A primary constructor's parameter is a field of the twin, which the emitter always assigns
        // (found in review, #418): `class C(int mark) : I` beside a default `I.Mark()` held `this.mark`
        // over the prototype's `mark()`. A record's are its positional properties, counted above.
        foreach (var parameter in PrimaryParameters(declared))
        {
            var name = parameter.ToCamelCase();
            var shown = $"'{declared.Name}({parameter})', a primary constructor's parameter the twin holds as a field";
            taken.TryAdd(name, shown);
            if (!inherited.TryGetValue(name, out var holder) || !holder.FromInterface) continue;
            Refuse($"{shown}, lowers to `{name}`, and so does {holder.Owner}. C# reaches that member only through its "
                + "interface, and a JavaScript class chain has one member per name, so the field would answer the "
                + "interface's calls in its place. Give it its own name.");
        }

        foreach (var (implementation, _, contract) in DefaultInterfaceMembers.Of(declared, model.Compilation))
            foreach (var name in Claimed(implementation))
                if (RefusedOn(name, implementation, contract)) break;

        bool RefusedOn(string name, ISymbol implementation, ISymbol? contract)
        {
            var owner = Owner(implementation);
            // A default, or a private helper copied with one, on a name the twin holds itself (#1146).
            if (MembersOnOneName.ADefaultOn(type, isComponent, name, model) is { } held)
            {
                Refuse($"'{declared.Name}' takes the default {owner}, which lowers to `{name}`, {held}");
                return true;
            }
            if (taken.TryGetValue(name, out var earlier))
            {
                Refuse($"'{declared.Name}' takes the default {owner}, which lowers to `{name}`, and so does {earlier}. "
                    + "C# reaches a default through its interface, and the twin holds it as a member of its own, one "
                    + $"per name, so it would keep one of them. Declare {implementation.DeclaredName()} in "
                    + $"'{declared.Name}', or give one of them its own name.");
                return true;
            }
            taken[name] = owner;
            // The same interface member's default, more specific here than in the base, is the
            // override the language picks, and the prototype chain honours it.
            if (!inherited.TryGetValue(name, out var holder)
                || (holder.Contract is not null && contract is not null
                    && SymbolEqualityComparer.Default.Equals(holder.Contract, contract)))
                return false;
            Refuse($"'{declared.Name}' takes the default {owner}, which lowers to `{name}`, and so does {holder.Owner}. "
                + "A JavaScript class chain has one member per name, so one of them would answer the other's calls. "
                + "Give one of them its own name.");
            return true;
        }
    }

    /// <summary>The names a default holds on its twin: a member's own, and a default event's two accessors
    /// (<see cref="CodeGen.EventAccessors.Name"/>, #1511), never the event's name, which the twin leaves free.</summary>
    private static IEnumerable<string> Claimed(ISymbol implementation) =>
        implementation is IEventSymbol e
            ? [CodeGen.EventAccessors.Name("add", Lowered(e)), CodeGen.EventAccessors.Name("remove", Lowered(e))]
            : [Lowered(implementation)];

    /// <summary>The parameters of a class's or a struct's primary constructor, which the twin assigns
    /// to fields of the same name. A record's are its positional properties, members already.</summary>
    private static IEnumerable<string> PrimaryParameters(INamedTypeSymbol type) =>
        type.IsRecord
            ? []
            : type.ReadDeclarations().Select(reference => reference.GetSyntax())
                .OfType<TypeDeclarationSyntax>()
                .SelectMany(declaration => declaration.ParameterList?.Parameters ?? default)
                .Select(parameter => parameter.Identifier.ValueText);

    /// <summary>A name along a twin's chain: who holds it, whether it came from an interface, and the
    /// interface member it answers (none for a member a class declares, or for a private helper).</summary>
    private readonly record struct Holder(string Owner, bool FromInterface, ISymbol? Contract);

    /// <summary>The name a member is written under in its twin (<see cref="MemberTwinNameExtensions"/>): an
    /// explicit implementation, which Roslyn names after its interface (`IShape.Describe`), under the
    /// member's own name, a comparer's two under theirs, and a field in its slot.</summary>
    private static string Lowered(ISymbol member) => member.NameReached();

    /// <summary>How a member reads in a message: an explicit implementation by its interface and its
    /// own name (<c>IOne.M</c>), which Roslyn names by the interface's full name.</summary>
    private static string Shown(ISymbol member) => member switch
    {
        IMethodSymbol { ExplicitInterfaceImplementations: [var method, ..] } => $"{method.ContainingType.Name}.{method.Name}",
        IPropertySymbol { ExplicitInterfaceImplementations: [var property, ..] } => $"{property.ContainingType.Name}.{property.Name}",
        _ => member.Name,
    };

    private static string Owner(ISymbol implementation) =>
        $"'{implementation.ContainingType.Name}.{implementation.DeclaredName()}'";

    /// <summary>
    /// The members a twin writes on an instance or its prototype: fields, events, properties and
    /// methods, an explicit implementation under its member's own name, and nothing the compiler
    /// declares itself. A field takes its name too: <c>class C : I { public int Mark; }</c> beside a
    /// default <c>I.Mark()</c> gave the twin two members named <c>mark</c>, and so did an explicit
    /// <c>IA.M()</c> beside a default <c>IB.M()</c>, and an event, which lowers to an instance field
    /// (all found in review, #418). An indexer takes the names its twin's two methods have, which
    /// <see cref="Names"/> checks within one declaration (#427); along the chain it is not checked yet.
    /// </summary>
    private static IEnumerable<ISymbol> InstanceMembers(INamedTypeSymbol type) =>
        type.GetMembers().Where(member => !member.IsStatic && !member.IsImplicitlyDeclared
            && member is IFieldSymbol or IEventSymbol or IPropertySymbol { IsIndexer: false }
                or IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation }
            // A server-only method never reaches a twin, so it takes no name there (asked in review,
            // #418, for a component's, and so for every type's since #816), as CheckInherited leaves it
            // out too.
            && !(member is IMethodSymbol && PlainClassModule.IsServerOnly(member)));

    /// <summary>
    /// A method whose name a BASE already takes (see the type's remarks): the first inherited method
    /// under the same lowered name and static-ness that this one does not override, in the bases the
    /// source declares.
    /// </summary>
    private static void CheckInherited(TypeDeclarationSyntax type, string sourcePath, bool isComponent,
        SemanticModel model, List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared)
            return;
        var allStatic = type.Modifiers.Any(SyntaxKind.StaticKeyword);
        foreach (var (method, isStatic) in Methods(type, allStatic, isComponent, model))
        {
            if (model.GetDeclaredSymbol(method) is not IMethodSymbol symbol) continue;
            var name = TwinMethodName.Of(symbol);
            if (Inherited(declared, symbol, name, isStatic) is not { } inherited) continue;
            var position = method.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            var where = inherited.ReadLocations().FirstOrDefault(location => location.IsInSource)?.GetLineSpan();
            var at = where is { } span ? $" ({Path.GetFileName(span.Path)} line {span.StartLinePosition.Line + 1})" : "";
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message =
                    $"'{type.Identifier.ValueText}.{Signature(method)}' lowers to `{(isStatic ? "static " : "")}{name}()`, "
                    + $"and so does '{inherited.ContainingType.Name}.{Displayed(inherited)}', "
                    + $"which it inherits{at}. A JavaScript class chain has one member per name, so the derived "
                    + "one would answer every call on both. Give each its own name.",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
        }
    }

    /// <summary>
    /// A member that lands on the slot of a field a base from another project holds on each instance
    /// (<see cref="FieldSlotExtensions.FieldItLandsOn"/>, #740): the field would hide it, so every access
    /// to the member would answer the field. A partial method with no implementation is no member of the
    /// twin, and lands on nothing (found in Copilot's review of #931). A component's server-only method
    /// never meets one either: every class a component derives from is a component, whose fields keep
    /// their own refusal and never move.
    /// </summary>
    private static void CheckInheritedFields(TypeDeclarationSyntax type, string sourcePath, SemanticModel model,
        List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        foreach (var member in declared.GetMembers())
        {
            if (member is IMethodSymbol { IsPartialDefinition: true, PartialImplementationPart: null }) continue;
            if (member.FieldItLandsOn() is not { } field) continue;
            if (member.ReadLocations().FirstOrDefault(location => location.SourceTree == type.SyntaxTree
                    && type.Span.Contains(location.SourceSpan)) is not { } declaredAt)
                continue;
            var position = declaredAt.GetLineSpan().StartLinePosition;
            var where = field.ReadLocations().FirstOrDefault(location => location.IsInSource)?.GetLineSpan();
            var at = where is { } span ? $" ({Path.GetFileName(span.Path)} line {span.StartLinePosition.Line + 1})" : "";
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message =
                    $"'{type.Identifier.ValueText}.{member.DeclaredName()}' lowers to `{member.MemberTwinName()}`, and so does the "
                    + $"field '{field.ContainingType.Name}.{field.Name}', which it inherits from {field.ContainingAssembly.Name}{at}. "
                    + "The base's twin holds the field on each instance, where it hides the member, so every access to "
                    + $"'{member.DeclaredName()}' would answer the field. A field moves aside for a member its own project "
                    + "declares, never for one another project declares: rename one of them.",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
            return;
        }
    }

    /// <summary>
    /// A member on the key a member of a base the source declares holds on its twin, where one of the two
    /// is not a method (#1173), <see cref="CheckInherited"/> judging two methods: the twins of a class chain
    /// hold one member per key, as one twin does (<see cref="MembersOnOneName"/>, #1146), and one of the two
    /// answered every access to the other. <c>Base.Size =&gt; 3</c> beneath a derived <c>size()</c> made
    /// <c>new Derived().Size</c> a function, and a value held on each instance hid a getter of its name. A
    /// key is the lowered name and whether the member is static, a class inheriting its base's statics
    /// through its constructor (<c>Derived.size</c> reaches <c>Base.size</c> unless <c>Derived</c> holds one).
    /// An override is the member it overrides, a method that hides one holds a name of its own
    /// (<see cref="TwinMethodName"/>, #563), a static that hides a base's static of its own C# name is
    /// reached through its own class, as the base's is through the base, and a field that moves is in a slot of its own
    /// (<see cref="FieldSlotExtensions"/>, #396, #1175), so none of them is refused. An indexer is not judged
    /// along the chain yet, an explicit implementation is <see cref="CheckExplicitImplementations"/>', and a
    /// field of a base another project declares is <see cref="CheckInheritedFields"/>'.
    /// </summary>
    private static void CheckInheritedKeys(TypeDeclarationSyntax type, string sourcePath, SemanticModel model,
        List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        var own = declared.GetMembers()
            .Where(member => HoldsAKey(member)
                && member.ReadLocations().Any(at => at.SourceTree == type.SyntaxTree && type.Span.Contains(at.SourceSpan)))
            .OrderBy(member => member.ReadLocations()[0].SourceSpan.Start);
        foreach (var member in own)
        {
            var key = KeyOf(member);
            if (InheritedKey(declared, member, key) is not { } inherited) continue;
            var where = inherited.ReadLocations().FirstOrDefault(location => location.IsInSource)?.GetLineSpan();
            var at = where is { } span ? $" ({Path.GetFileName(span.Path)} line {span.StartLinePosition.Line + 1})" : "";
            var kind = member.IsStatic ? "static " : "";
            Refuse(errors, sourcePath, member, type,
                $"'{declared.Name}.{Displayed(member)}' lowers to `{kind}{key}`, and so does "
                + $"'{inherited.ContainingType.Name}.{Displayed(inherited)}', which it inherits{at}. A JavaScript class "
                + $"chain holds one {kind}member per name, so one of them would answer every access to the other. Give "
                + "each its own name.");
            return;
        }
    }

    /// <summary>A member the twin holds under a key: a field, a property, an event or a method, none the
    /// compiler declares, none kept on the server, none implementing an interface explicitly, and no
    /// defining half of a partial method that has no implementation.</summary>
    private static bool HoldsAKey(ISymbol member) =>
        !member.IsImplicitlyDeclared && !ExplicitImplementations.StaysOnTheServer(member) && member switch
        {
            IFieldSymbol => true,
            IPropertySymbol { IsIndexer: false, ExplicitInterfaceImplementations.Length: 0 } => true,
            IEventSymbol { ExplicitInterfaceImplementations.Length: 0 } => true,
            IMethodSymbol { MethodKind: MethodKind.Ordinary } method =>
                !(method.IsPartialDefinition && method.PartialImplementationPart is null),
            _ => false,
        };

    /// <summary>The name <paramref name="member"/> holds on its twin: a method's own
    /// (<see cref="TwinMethodName"/>), a field's slot, and any other member's lowered name.</summary>
    private static string KeyOf(ISymbol member) =>
        member is IMethodSymbol method ? TwinMethodName.Of(method) : member.MemberTwinName();

    /// <summary>The member of a base the source declares on <paramref name="member"/>'s key, or null: one
    /// it does not override, of which one at least is not a method.</summary>
    private static ISymbol? InheritedKey(INamedTypeSymbol declared, ISymbol member, string key)
    {
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        for (var current = declared.BaseType;
             current is { DeclaringSyntaxReferences.Length: > 0 } && seen.Add(current);
             current = current.BaseType)
        {
            foreach (var candidate in current.GetMembers())
            {
                if (candidate.IsStatic != member.IsStatic || !HoldsAKey(candidate) || KeyOf(candidate) != key) continue;
                if (member is IMethodSymbol && candidate is IMethodSymbol) continue;
                if (OverridesMember(member, candidate)) continue;
                // A static that hides a base's static of its own name is reached through its own class, and
                // C# binds the base's through the base: `Derived.Default` and `Base.Default` are two statics.
                if (member.IsStatic && member.Name == candidate.Name) continue;
                return candidate;
            }
        }
        return null;
    }

    /// <summary>Whether <paramref name="member"/> overrides <paramref name="candidate"/>, a property or an
    /// event along its chain of overrides.</summary>
    private static bool OverridesMember(ISymbol member, ISymbol candidate)
    {
        for (var overridden = Overridden(member); overridden is not null; overridden = Overridden(overridden))
            if (SymbolEqualityComparer.Default.Equals(overridden.OriginalDefinition, candidate.OriginalDefinition)) return true;
        return false;

        static ISymbol? Overridden(ISymbol symbol) => symbol switch
        {
            IPropertySymbol property => property.OverriddenProperty,
            IEventSymbol handler => handler.OverriddenEvent,
            _ => null,
        };
    }

    /// <summary>How a message names a member: a method with its parameters' types.</summary>
    private static string Displayed(ISymbol member) => member is IMethodSymbol method
        ? $"{method.Name}({string.Join(", ", method.Parameters.Select(p => p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)))})"
        : member.Name;

    /// <summary>The inherited method <paramref name="method"/> would take over, or null: one that holds
    /// the name it holds on the twin (<see cref="TwinMethodName"/>) and that it does not override. A base
    /// the source does not declare ends the walk: its twin is the runtime's. A server-only method is left
    /// out of every twin (#816), so along any chain it takes no name.</summary>
    private static IMethodSymbol? Inherited(INamedTypeSymbol declared, IMethodSymbol method, string name, bool isStatic)
    {
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        for (var current = declared.BaseType;
             current is { DeclaringSyntaxReferences.Length: > 0 } && seen.Add(current);
             current = current.BaseType)
        {
            foreach (var member in current.GetMembers().OfType<IMethodSymbol>())
            {
                if (member.MethodKind != MethodKind.Ordinary || member.IsImplicitlyDeclared) continue;
                if (member.IsStatic != isStatic || TwinMethodName.Of(member) != name) continue;
                if (member.ExplicitInterfaceImplementations.Length > 0 || Overrides(method, member)) continue;
                // A defining half of a partial method reaches no twin, nor does a server-only one.
                if (member.IsPartialDefinition && member.PartialImplementationPart is null) continue;
                if (PlainClassModule.IsServerOnly(member)) continue;
                return member;
            }
        }
        return null;
    }

    /// <summary>
    /// A member of an interface the type answers with a method that holds a name of its own because it
    /// hides one (<see cref="TwinMethodName"/>, #563): a call through the interface reaches the member by
    /// the interface's name, which the hidden member holds on the twin, so it would reach the hidden one,
    /// where C# reaches the method that hides it. Refused, as a name the twin cannot hold twice is. A
    /// typed <c>Equals</c> holds a name of its own (<see cref="TwinMethodName.TypedEquals"/>), and a call
    /// through the interface reaches it by the contract it binds, which the twin's <c>static $equatable</c>
    /// maps to it, never by name, so it is not refused. The <c>Add</c> and the <c>Remove</c> a dictionary takes a pair by
    /// hold a name of their own too (<see cref="TwinMethodName.OfAPair"/>), which the runtime reaches where the call binds
    /// <c>ICollection&lt;T&gt;</c>'s, and no other interface's call does: it ran the ones that take a key, with the pair (#3288).
    /// </summary>
    private static void CheckHidingImplementations(TypeDeclarationSyntax type, string sourcePath, SemanticModel model,
        List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        foreach (var contract in declared.AllInterfaces.SelectMany(face => face.GetMembers().OfType<IMethodSymbol>()))
        {
            if (declared.FindImplementationForInterfaceMember(contract) is not IMethodSymbol { MethodKind: MethodKind.Ordinary } answer
                || !TwinMethodName.HoldsANameOfItsOwn(answer)
                || TwinMethodName.Of(answer) == TwinMethodName.Of(contract)
                || CodeGen.Strategies.ElementEquality.ContractKey(contract) is not null
                || IsACollections(contract) && TwinMethodName.OfAPair(TwinMethodName.Slot(answer)) is not null)
                continue;
            var position = type.Identifier.GetLocation().GetLineSpan().StartLinePosition;
            var answers = $"'{answer.ContainingType.Name}.{answer.Name}' answers '{contract.ContainingType.Name}.{contract.Name}' "
                + $"for '{declared.Name}'";
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                // Beside an explicit implementation of its name, the explicit one holds that name (#708).
                Message = TwinMethodName.ExplicitBeside(answer) is { ExplicitInterfaceImplementations: [var other, ..] }
                    ? $"{answers}, and the explicit implementation of '{other.ContainingType.Name}.{other.Name}' beside it holds "
                        + $"`{Lowered(contract)}`, so its twin holds it as `{TwinMethodName.Of(answer)}()`. A call through "
                        + $"'{contract.ContainingType.Name}' reaches the member by its own name, so it would reach the explicit one. "
                        + $"Answer '{contract.ContainingType.Name}.{contract.Name}' explicitly too, or give this method a name of its own."
                    : TwinMethodName.OfAComparer(TwinMethodName.Slot(answer)) is not null
                        ? $"{answers}, and a comparer's of the same signature too, so its twin holds it as `{TwinMethodName.Of(answer)}()`, the "
                            + "name a comparer is asked by. A call through "
                            + $"'{contract.ContainingType.Name}' reaches the member as `{Lowered(contract)}`, which it does not answer. "
                            + $"Answer '{contract.ContainingType.Name}.{contract.Name}' explicitly, or give it a name of its own."
                    : TwinMethodName.OfAPair(TwinMethodName.Slot(answer)) is not null
                        ? $"{answers}, and the dictionary's own over a pair too, so its twin holds it as `{TwinMethodName.Of(answer)}()`, beside "
                            + $"the `{Lowered(contract)}` that takes a key. A call through '{contract.ContainingType.Name}' reaches the member "
                            + "by its own name, so it would reach the one that takes a key, with the pair. Give the interface's member a "
                            + "name of its own."
                    : $"{answers}, and it hides an inherited member, so its twin holds it as "
                        + $"`{TwinMethodName.Of(answer)}()` and leaves `{Lowered(contract)}` to the member it hides. A call "
                        + "through the interface reaches the member by its own name, so it would reach the hidden one. "
                        + "Answer the interface with a method that hides nothing: give this one its own name, or override "
                        + "the member it hides.",
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
            return;
        }
    }

    /// <summary>Whether <paramref name="contract"/> is <c>ICollection&lt;T&gt;</c>'s own, which the runtime calls (<c>utils/collections.ts</c>).</summary>
    private static bool IsACollections(IMethodSymbol contract) =>
        contract.ContainingType.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_ICollection_T;

    /// <summary>
    /// An explicit interface implementation the twin writes holds the name of the member it implements,
    /// which every call through the interface reaches, so nothing else of that name can stand beside it on
    /// the twin's chain (#1139): another one the type writes under it (two interfaces' members of one name,
    /// or one interface over two type arguments), a member of the type's own the twin holds under it (a
    /// property, an event, an override, which fills its base's slot), or a member of a base the source
    /// declares, which the explicit one would answer for on every instance of the type. Each was written
    /// and the later replaced the other in silence. One that hands back what the member holding its name
    /// answers is not written (<see cref="ExplicitImplementations.LeavesOut"/>), and a method of the type's
    /// own beside one moves aside (<see cref="TwinMethodName.ExplicitBeside"/>), so neither is refused. A
    /// base's explicit implementation of the same interface member is the one the type re-implements, as
    /// C# reaches it, and stays.
    /// </summary>
    private static void CheckExplicitImplementations(TypeDeclarationSyntax type, string sourcePath, SemanticModel model,
        List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        var written = declared.GetMembers().Where(ExplicitImplementations.IsExplicit)
            .Select(member => (Name: ExplicitImplementations.NameOf(member), member.IsStatic))
            .Distinct()
            .SelectMany(key => ExplicitImplementations.Written(declared, key.Name, key.IsStatic))
            .OrderBy(member => member.ReadLocations().FirstOrDefault()?.SourceSpan.Start ?? 0)
            .ToList();
        foreach (var held in written)
        {
            var name = ExplicitImplementations.NameOf(held);
            var lowered = $"`{(held.IsStatic ? "static " : "")}{name}{(held is IMethodSymbol ? "()" : "")}`";
            if (written.FirstOrDefault(other => !SymbolEqualityComparer.Default.Equals(other, held)
                    && ExplicitImplementations.NameOf(other) == name && other.IsStatic == held.IsStatic) is { } second)
            {
                Refuse(errors, sourcePath, second, type,
                    $"'{declared.Name}' implements '{Answering(held)}' and '{Answering(second)}' explicitly, and both lower to "
                    + $"{lowered}. A call through an interface reaches its member by the member's name, whatever type "
                    + "implements it, and a JavaScript class holds one member per name, so one of them would answer the "
                    + $"other's calls. Where the two answer alike, have one hand back what the other answers{Through(second, held)}; "
                    + "otherwise give one of the interfaces' members a name of its own.");
                return;
            }
            if (!held.IsStatic && ReadByTheRuntime.TryGetValue(name, out var read))
            {
                Refuse(errors, sourcePath, held, type,
                    $"'{declared.Name}' implements '{Answering(held)}' explicitly, which lowers to {lowered}, the name the "
                    + $"runtime reads for {read} of every object, which C# answers with the type's own. A JavaScript class "
                    + "holds one member per name, so the explicit one would answer those too. Give the interface's member a "
                    + "name of its own.");
                return;
            }
            if (Beside(declared, held, name) is { } own)
            {
                Refuse(errors, sourcePath, held, type,
                    $"'{declared.Name}.{Answering(own)}' lowers to {lowered}, and so does the explicit implementation "
                    + $"'{Answering(held)}' beside it, which holds that name for every call through '{Display(Face(held)!)}'. "
                    + "A JavaScript class holds one member per name, so one of them would answer the other's calls. Where "
                    + $"they answer alike, have the explicit one hand back what '{Answering(own)}' answers{Through(held, own)}; "
                    + $"otherwise give '{Answering(own)}' a name of its own.");
                return;
            }
            if (held.IsStatic || InheritedOn(declared, held, name) is not { } inherited) continue;
            var where = inherited.ReadLocations().FirstOrDefault(location => location.IsInSource)?.GetLineSpan();
            var at = where is { } span ? $" ({Path.GetFileName(span.Path)} line {span.StartLinePosition.Line + 1})" : "";
            var (other, reached) = ExplicitImplementations.IsExplicit(inherited)
                ? ($"the explicit implementation of '{Answering(inherited)}' it inherits from '{inherited.ContainingType.Name}'{at}",
                    $"every call through '{Display(Face(inherited)!)}' on a '{declared.Name}' too")
                : ($"'{inherited.ContainingType.Name}.{Answering(inherited)}', which it inherits{at}",
                    $"every call to '{inherited.ContainingType.Name}.{Answering(inherited)}' on a '{declared.Name}'");
            Refuse(errors, sourcePath, held, type,
                $"'{declared.Name}' implements '{Answering(held)}' explicitly, which lowers to {lowered}, and so does "
                + $"{other}. A JavaScript class chain holds one member per name, so the explicit one would answer "
                + $"{reached}. Where they answer alike, have "
                + $"the explicit one hand back what '{Answering(inherited)}' answers{Through(held, inherited)}; otherwise give "
                + "one of them a name of its own.");
            return;
        }
    }

    /// <summary>The names the runtime reads on any object for a member of <c>object</c>'s, each with what it
    /// reads it for: an explicit implementation can hold none of them (#1139), since <c>IProbe.Equals(object)</c>
    /// written as <c>equals</c> answered every comparison of a set, a list's <c>Contains</c> and
    /// <c>object.Equals</c>, and the reference comparison inside it called itself.</summary>
    private static readonly Dictionary<string, string> ReadByTheRuntime = new(StringComparer.Ordinal)
    {
        ["equals"] = "`Equals(object)`, which `object.Equals`, a list's `Contains` and a set's or a dictionary's comparison ask",
        ["getHashCode"] = "`GetHashCode()`, which a set and a dictionary ask",
        ["toString"] = "`ToString()`, which a conversion to text and an interpolation ask",
    };

    /// <summary>A member the type declares, no explicit implementation, that its twin holds under
    /// <paramref name="name"/> on <paramref name="held"/>'s side, beside the explicit one: a method the name
    /// stays with (an override fills its base's slot, and one that moved aside holds another), a property or
    /// an event, or a field that stays in its slot (<see cref="FieldSlotExtensions.TwinSlot"/>): an instance
    /// field of a class moves aside for it, and a static one does not.</summary>
    private static ISymbol? Beside(INamedTypeSymbol type, ISymbol held, string name) =>
        type.GetMembers().FirstOrDefault(member => member.IsStatic == held.IsStatic && !member.IsImplicitlyDeclared
            && !ExplicitImplementations.IsExplicit(member) && HeldUnder(member) == name);

    /// <summary>The first member of a base the source declares that its twin holds under <paramref name="name"/>,
    /// which <paramref name="held"/> would stand over on the twin's chain: any but an explicit implementation
    /// of an interface member <paramref name="held"/> implements too, which the type re-implements.</summary>
    private static ISymbol? InheritedOn(INamedTypeSymbol type, ISymbol held, string name)
    {
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        for (var current = type.BaseType;
             current is { DeclaringSyntaxReferences.Length: > 0 } && seen.Add(current);
             current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member.IsStatic || member.IsImplicitlyDeclared) continue;
                if (ExplicitImplementations.IsExplicit(member))
                {
                    // The base's twin is written from its definition, and the contracts compared as each type
                    // constructs them: IGet<int>.Get in a base is no re-implementation of IGet<string>.Get.
                    if (ExplicitImplementations.NameOf(member) == name && !Contracts(member).Intersect(Contracts(held), SymbolEqualityComparer.Default).Any()
                        && ExplicitImplementations.Written(current, name, isStatic: false)
                            .Any(written => SymbolEqualityComparer.Default.Equals(written.OriginalDefinition, member.OriginalDefinition)))
                        return member;
                    continue;
                }
                if (HeldUnder(member) == name) return member;
            }
        }
        return null;
    }

    /// <summary>The name a member that is no explicit implementation holds on its twin, or null for one the
    /// twin holds under no name of the explicit ones' kind: a method by the name it holds
    /// (<see cref="TwinMethodName"/>), a property or an event by its own, a field by its slot, and an indexer,
    /// a method that never reaches a twin, or one the compiler declares, by none.</summary>
    private static string? HeldUnder(ISymbol member) => member switch
    {
        // An abstract method holds the name its overrides fill, though the base's twin writes nothing for
        // it (Copilot's second review of #1139).
        IMethodSymbol { MethodKind: MethodKind.Ordinary } method
            when !method.IsHostOnly() && !(method.IsPartialDefinition && method.PartialImplementationPart is null) =>
            TwinMethodName.Of(method),
        IPropertySymbol { IsIndexer: false } or IEventSymbol { ExplicitInterfaceImplementations.IsEmpty: true } => Lowered(member),
        // A field by the slot it lives in, which an instance field moves for a member of its name and a
        // static one does not (Copilot's third review of #1139).
        IFieldSymbol => Lowered(member),
        _ => null,
    };

    /// <summary>The interface members an explicit implementation implements, over the type arguments its type
    /// gives the interface.</summary>
    private static IEnumerable<ISymbol> Contracts(ISymbol member) => member switch
    {
        IMethodSymbol method => method.ExplicitInterfaceImplementations,
        IPropertySymbol property => property.ExplicitInterfaceImplementations,
        _ => [],
    };

    /// <summary>The interface an explicit implementation answers, or null for any other member.</summary>
    private static INamedTypeSymbol? Face(ISymbol member) => member switch
    {
        IMethodSymbol { ExplicitInterfaceImplementations: [var method, ..] } => method.ContainingType,
        IPropertySymbol { ExplicitInterfaceImplementations: [var property, ..] } => property.ContainingType,
        _ => null,
    };

    /// <summary>
    /// The hand-off that makes <paramref name="member"/> answer as <paramref name="other"/>, as a reader
    /// writes it after a colon (<c>string IBar.Run() =&gt; ((IFoo)this).Run();</c>), where the two are
    /// instance members of one shape, and nothing where they are not.
    /// </summary>
    private static string Through(ISymbol member, ISymbol other)
    {
        if (member.IsStatic || Shape(member) is not { } shape || shape != Shape(other)) return "";
        var face = ExplicitImplementations.IsExplicit(other) ? $"(({Display(Face(other)!)})this)." : "";
        if (member is IPropertySymbol property)
        {
            var read = $"{face}{other.DeclaredName()}";
            var accessors = property.SetMethod is { } setter
                ? $" {{ get => {read}; {(setter.IsInitOnly ? "init" : "set")} => {read} = value; }}"
                : $" => {read};";
            return $": `{Display(property.Type)} {Display(Face(member)!)}.{member.DeclaredName()}{accessors}`";
        }
        if (member is not IMethodSymbol method) return "";
        var generics = method.Arity > 0 ? $"<{string.Join(", ", method.TypeParameters.Select(parameter => parameter.Name))}>" : "";
        var declared = string.Join(", ", method.Parameters.Select(parameter => $"{Passing(parameter)}{Display(parameter.Type)} {parameter.Name}"));
        var passed = string.Join(", ", method.Parameters.Select(parameter => $"{Passing(parameter)}{parameter.Name}"));
        return $": `{Display(method.ReturnType)} {Display(Face(member)!)}.{member.DeclaredName()}{generics}({declared}) => "
            + $"{face}{other.DeclaredName()}({passed});`";
    }

    /// <summary>What a member takes and answers, which two members share to hand one off to the other.</summary>
    private static string? Shape(ISymbol member) => member switch
    {
        IMethodSymbol method => $"{method.Arity}:{Display(method.ReturnType)}("
            + $"{string.Join(", ", method.Parameters.Select(parameter => Passing(parameter) + Display(parameter.Type)))})",
        IPropertySymbol property => Display(property.Type),
        _ => null,
    };

    /// <summary>How a parameter is passed, as C# writes it before it: <c>ref </c>, <c>out </c>, <c>in </c>
    /// or nothing.</summary>
    private static string Passing(IParameterSymbol parameter) => parameter.RefKind switch
    {
        RefKind.Ref => "ref ",
        RefKind.Out => "out ",
        RefKind.In => "in ",
        _ => "",
    };

    /// <summary>Refuses a type at a member of it, where the type's own declaration shows it.</summary>
    private static void Refuse(List<CompilationError> errors, string sourcePath, ISymbol member, TypeDeclarationSyntax type,
        string message)
    {
        var location = member.ReadLocations().FirstOrDefault(at => at.SourceTree == type.SyntaxTree && type.Span.Contains(at.SourceSpan))
            ?? type.Identifier.GetLocation();
        var position = location.GetLineSpan().StartLinePosition;
        errors.Add(new CompilationError
        {
            Code = "EQ1007",
            Message = message,
            SourcePath = sourcePath,
            Line = position.Line + 1,
            Column = position.Character + 1,
        });
    }

    /// <summary>
    /// A sequence's twin has ONE iteration and ONE <c>current</c> where C# lets members answer apart
    /// (<see cref="IterableTwin"/>, #612): LINQ, a spread, <c>string.Join</c> and a <c>foreach</c> over each
    /// interface of the type walk its <c>[Symbol.iterator]</c>, and a walk of an enumerator reads its
    /// <c>current</c>. So a type that implements <c>IEnumerable&lt;T&gt;</c>, or <c>IEnumerator&lt;T&gt;</c>,
    /// over two types walked one sequence for both, and a member the twin holds once with another, the
    /// non-generic <c>GetEnumerator()</c> or a <c>Current</c>, answered as that one: refused, each where C#
    /// may answer otherwise (Copilot's second review of #708). A member that hands back what the other
    /// answers (<c>=&gt; GetEnumerator();</c>, <c>=&gt; Current;</c>) answers alike, which is what the
    /// interfaces' contract asks and what the shapes C# writes do. A type is refused for what it adds: a
    /// base refused on its own is not refused again in each type derived from it, nor a pair of members
    /// it inherits whole.
    /// </summary>
    private static void CheckSequences(TypeDeclarationSyntax type, string sourcePath, SemanticModel model,
        List<CompilationError> errors)
    {
        if (model.SyntaxTree != type.SyntaxTree || model.GetDeclaredSymbol(type) is not INamedTypeSymbol declared) return;
        void Refuse(SyntaxToken at, string message)
        {
            var position = at.GetLocation().GetLineSpan().StartLinePosition;
            errors.Add(new CompilationError
            {
                Code = "EQ1007",
                Message = message,
                SourcePath = sourcePath,
                Line = position.Line + 1,
                Column = position.Character + 1,
            });
        }

        foreach (var kind in new[] { SpecialType.System_Collections_Generic_IEnumerable_T, SpecialType.System_Collections_Generic_IEnumerator_T })
        {
            var faces = IterableTwin.Over(declared, kind);
            if (faces.Count < 2 || declared.BaseType is { } inherited && IterableTwin.Over(inherited, kind).Count > 1) continue;
            var listed = string.Join(" and ", faces.Select(face => $"'{Display(face)}'"));
            Refuse(type.Identifier, kind == SpecialType.System_Collections_Generic_IEnumerable_T
                ? $"'{declared.Name}' implements {listed}, and its twin has one iteration, `[Symbol.iterator]`, which LINQ, "
                    + "a spread, `string.Join` and a `foreach` over each of them walk, so one of them would walk the other's "
                    + "sequence. Implement one of them, and hand the other out through a member of its own."
                : $"'{declared.Name}' implements {listed}, and its twin has one `current`, which every walk of it reads, so "
                    + "one of them would read the other's. Implement one of them, and hand the other out through a member of "
                    + "its own.");
            return;
        }

        foreach (var (member, held) in IterableTwin.HeldOnce(declared))
        {
            if (!DeclaredIn(member, declared) && !DeclaredIn(held, declared)) continue;
            if (IterableTwin.AnswersAs(member, held, model.Compilation)) continue;
            var (one, does, walk) = member is IMethodSymbol
                ? ($"walks one sequence in the browser, the one its twin's iteration gets from '{Answering(held)}'",
                    "return it", "walk")
                : ($"has one `current` in the browser, its twin's '{Answering(held)}'", "read it", "read");
            Refuse(DeclaredIn(member, declared) ? Identifier(member) ?? type.Identifier : type.Identifier,
                $"'{declared.Name}' {one}, and '{Answering(member)}' does not {does} through '{Answering(held)}', so it may "
                + $"answer otherwise, which C# allows, where a walk through it would {walk} the twin's. Return what "
                + $"'{Answering(held)}' returns, through it: `{Form(member, held)}`.");
            return;
        }
    }

    /// <summary>The declaration of <paramref name="member"/> that hands back what <paramref name="held"/>
    /// answers: <c>IEnumerator IEnumerable.GetEnumerator() =&gt; GetEnumerator();</c>, and an explicit
    /// <paramref name="held"/> through its interface.</summary>
    private static string Form(ISymbol member, ISymbol held)
    {
        ITypeSymbol? type = member switch
        {
            IMethodSymbol method => method.ReturnType,
            IPropertySymbol property => property.Type,
            _ => null,
        };
        var call = member is IMethodSymbol ? "()" : "";
        var face = Face(held);
        var through = face is null ? held.Name : $"(({Display(face)})this).{held.DeclaredName()}";
        return $"{(type is null ? "" : Display(type) + " ")}{Answering(member)} => {through}{call};";
    }

    /// <summary>Whether <paramref name="member"/> is declared by <paramref name="type"/> itself.</summary>
    private static bool DeclaredIn(ISymbol member, INamedTypeSymbol type) =>
        SymbolEqualityComparer.Default.Equals(member.ContainingType.OriginalDefinition, type.OriginalDefinition);

    /// <summary>Where a member's name is written, for an error that points at it.</summary>
    private static SyntaxToken? Identifier(ISymbol member) =>
        member.ReadDeclarations().FirstOrDefault()?.GetSyntax() switch
        {
            MethodDeclarationSyntax method => method.Identifier,
            PropertyDeclarationSyntax property => property.Identifier,
            _ => null,
        };

    /// <summary>How an interface member's implementation reads in a message: an explicit one by its
    /// interface as C# writes it (<c>IEnumerator&lt;int&gt;.Current</c>), any other by its own name.</summary>
    private static string Answering(ISymbol member)
    {
        var face = Face(member);
        var name = member.DeclaredName() + (member is IMethodSymbol ? "()" : "");
        return face is null ? name : $"{Display(face)}.{name}";
    }

    /// <summary>A type as C# writes it, its namespace left out.</summary>
    private static string Display(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

    private static bool Overrides(IMethodSymbol method, IMethodSymbol candidate)
    {
        for (var overridden = method.OverriddenMethod; overridden is not null; overridden = overridden.OverriddenMethod)
            if (SymbolEqualityComparer.Default.Equals(overridden.OriginalDefinition, candidate.OriginalDefinition))
                return true;
        return false;
    }

    /// <summary>The methods that take a name in the twin, in declaration order, with whether each
    /// one is static there.</summary>
    private static IEnumerable<(MethodDeclarationSyntax Method, bool Static)> Methods(TypeDeclarationSyntax type,
        bool allStatic, bool isComponent, SemanticModel? model)
    {
        foreach (var member in type.TwinMembers())
        {
            switch (member)
            {
                case MethodDeclarationSyntax method when TakesAName(method, isComponent, model):
                    yield return (method, allStatic || method.Modifiers.Any(SyntaxKind.StaticKeyword));
                    break;

                case ExtensionBlockDeclarationSyntax block:
                    foreach (var extension in block.Members.OfType<MethodDeclarationSyntax>()
                                 .Where(extension => TakesAName(extension, isComponent: false, model)))
                        yield return (extension, true);
                    break;
            }
        }
    }

    /// <summary>
    /// The defining half of a partial method is the same method as its implementation, and names
    /// nothing of its own. A <c>[ServerOnly]</c> method never reaches a twin, whatever type declares
    /// it (<see cref="Parser.ComponentParser.StaysOnTheServer"/>). An
    /// abstract method does take its name, though the base's twin writes nothing for it: the
    /// subclass that implements it writes it, over any overload the base carried.
    /// <para>
    /// An explicit interface implementation is left out here: its name is the interface member's, which
    /// the author cannot give another, so "rename it" is no answer, and a method of the type's own beside
    /// it moves aside to a name of its own (<see cref="TwinMethodName.ExplicitBeside"/>, #708). It is
    /// judged where what it holds is known (<see cref="CheckExplicitImplementations"/>, #1139): one that
    /// hands back what the member holding its name answers is not written, and one the twin writes on a
    /// name something else holds on its chain is refused, naming the interfaces.
    /// </para>
    /// </summary>
    internal static bool TakesAName(MethodDeclarationSyntax method, bool isComponent, SemanticModel? model)
    {
        if (method.ExplicitInterfaceSpecifier is not null) return false;
        if (method.Modifiers.Any(SyntaxKind.PartialKeyword) && method.Body is null && method.ExpressionBody is null)
            return false;
        return !Parser.ComponentParser.StaysOnTheServer(method, isComponent, model);
    }

    /// <summary><c>Compare(CodeDocument, CodeDocument)</c>: the name and the parameter types, which is
    /// what tells a reader the two apart.</summary>
    internal static string Signature(MethodDeclarationSyntax method) =>
        $"{method.Identifier.ValueText}({string.Join(", ", method.ParameterList.Parameters.Select(parameter => parameter.Type?.ValueText() ?? parameter.Identifier.ValueText))})";
}
