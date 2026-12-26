BASE=bd268d16b314dc62e78f3eb8318e807c1210e617
BRANCH=feat/a-fill-is-a-brush
PROJECTS="tests/eQuantic.UI.Web.Tests tests/eQuantic.UI.Native.Engine.Tests tests/eQuantic.UI.Server.Tests tests/eQuantic.UI.Compiler.Tests tests/eQuantic.UI.Email.Tests tests/eQuantic.UI.Conformance.Tests tests/eQuantic.UI.Testing.Tests samples/DefaultUIDashboard"
# The Web and native suites run WHOLE (25 Dec): the filtered ones passed over two defects #2569's full run met.
suites() {
  t Web "$F~eQuantic"
  t Native.Engine "$F~eQuantic"
  t Server "$F~EqJson|$F~Wire|$F~Prefetch|$F~Crossing|$F~Plumbing|$F~TypeStyle|$F~ServerPayload|$F~Hydrat|$F~ServerAction|$F~ServedRuntimeBudget|$F~DocumentBudget|$F~ServerData|$F~RuntimeSet|$F~ServedRuntimeCore"
  t Compiler "$F~HydrationSpecEmission|$F~HydrationCrossing|$F~HydrationAssert|$F~Held|$F~ServerTopicEmission|$F~SyntaxReads|$F~ReferencedProjects|$F~S1StyleTranspilation|$F~OneTypePerFile|$F~IrMigration|$F~DiagnosticsDocumented|$F~BclSurface|$F~AValueCrosses|$F~VocabularyValueHydration"
  t Email "$F~eQuantic"
  t Testing "$F~eQuantic"
  t Conformance "$F~Vocabulary|$F~ThemeValues|$F~MaterialPackageConformance|$F~Hydrat"
}
