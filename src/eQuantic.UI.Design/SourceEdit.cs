using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Design;

/// <summary>One file of the app, or of a project it references, that is not what it was.</summary>
/// <param name="Before">Its tree, or null for a file neither had.</param>
/// <param name="After">The one that takes its place, or null for a file that is gone.</param>
/// <param name="Project">The project a new file is of, or null for one of the app's own.</param>
internal readonly record struct SourceEdit(SyntaxTree? Before, SyntaxTree? After, ReferencedProject? Project = null);
