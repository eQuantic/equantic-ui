using System.Runtime.CompilerServices;

// The spreadsheet family draws a formula's completion list and argument hint with the code editor's own (#989, 7d):
// CodeOffers, and the views and the builder it places, are this assembly's internals, shared with the family rather
// than made public or copied. Declared in SOURCE, never as a project item: the package ships its sources at
// tools/source, which is what an app's build binds, and an attribute MSBuild generated would not be there.
[assembly: InternalsVisibleTo("eQuantic.UI.Spreadsheets")]
