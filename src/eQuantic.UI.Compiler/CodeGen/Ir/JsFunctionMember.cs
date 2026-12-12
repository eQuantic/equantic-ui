namespace eQuantic.UI.Compiler.CodeGen.Ir;

/// <summary><c>export [async ]function name&lt;T&gt;(parameters): annotation { body }</c>: a method that stands on its
/// own, with no class around it.</summary>
public sealed record JsFunctionMember(bool IsAsync, string Name, string TypeParameters, string Parameters,
    string Annotation, JsStatement Body) : JsClassMember;
