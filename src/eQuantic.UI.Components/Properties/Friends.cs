using System.Runtime.CompilerServices;

// The spreadsheet family draws a formula's completion list and argument hint with the code editor's own (#989, 7d):
// CodeOffers, and the views and the builder it places, are this assembly's internals, shared with the family rather
// than made public or copied.
[assembly: InternalsVisibleTo("eQuantic.UI.Spreadsheets")]
