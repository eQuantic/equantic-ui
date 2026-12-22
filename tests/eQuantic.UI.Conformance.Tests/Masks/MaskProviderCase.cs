namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// A case of the corpus's first layer: a mask in a culture with options, and the provider's operations run on it in
/// turn. An operation is written as a string: <c>add:1</c>, <c>addS:123</c>, <c>insertAt:5:9</c>, <c>insertAtS:0:12</c>,
/// <c>replace:3:x</c>, <c>replaceR:2:4:x</c>, <c>replaceS:0:abc</c>, <c>replaceSR:0:5:abc</c>, <c>removeAt:3</c>,
/// <c>removeRange:2:6</c>, <c>remove</c>, <c>set:12345</c> and <c>clear</c>.
/// </summary>
public sealed record MaskProviderCase(string Name, string Mask, string Culture, string[] Operations, MaskOptions Options);
