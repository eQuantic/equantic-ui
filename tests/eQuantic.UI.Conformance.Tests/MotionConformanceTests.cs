using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An animated value runs on the same simulation in .NET and in the browser (#1559). <c>CurveSimulation</c>, the
/// evaluator it eases with and the <c>ValueAnimation</c> that holds a node's run are written once, in the vocabulary,
/// and the runtime carries their transpiled twins, which an app's module reaches as it reaches any of the
/// vocabulary's. Each case reads a run at its start, inside it, at its end and past it, over each curve token, a
/// linear curve and one that overshoots, each repeat, and a value whose target moves mid-run, and the browser must
/// answer as .NET does, to the last digit: Photon draws the .NET number and the page draws the twin's. A twin that
/// eased on a smoothstep, or that scaled the velocity by milliseconds, answers otherwise.
/// </summary>
public class MotionConformanceTests
{
    private const string App = """
        using eQuantic.UI.Primitives;

        public static class Runs
        {
            public static string Read(Simulation run, double time) =>
                run.X(time) + "/" + run.Dx(time) + "/" + run.IsDone(time);

            public static string Value(ValueAnimation value, double nowMs) =>
                value.ValueAt(nowMs) + "/" + value.VelocityAt(nowMs) + "/" + value.IsMoving(nowMs);
        }
        """;

    private const string Overshoot = "new Curve(0.2f, 0.9f, 0.3f, 1.25f)";

    private const string Linear = "new Curve(0f, 0f, 1f, 1f)";

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("the eased progress of each curve",
            "return Curve.Standard.Ease(0.25f) + \"|\" + Curve.Decelerate.Ease(0.5f) + \"|\" + Curve.Accelerate.Ease(0.75f)"
            + $" + \"|\" + {Overshoot}.Ease(0.6f) + \"|\" + {Linear}.Ease(0.3f);"),
        ("a curve's ends and what lies past them",
            "return Curve.Standard.Ease(0f) + \"|\" + Curve.Standard.Ease(1f) + \"|\" + Curve.Standard.Ease(-0.5f)"
            + " + \"|\" + Curve.Standard.Ease(1.5f);"),
        ("the slope of each curve",
            "return CurveEvaluator.Slope(Curve.Standard, 0.25f) + \"|\" + CurveEvaluator.Slope(Curve.Decelerate, 0.5f)"
            + " + \"|\" + CurveEvaluator.Slope(Curve.Accelerate, 0.75f)"
            + $" + \"|\" + CurveEvaluator.Slope({Overshoot}, 0.6f) + \"|\" + CurveEvaluator.Slope({Linear}, 0.3f)"
            + " + \"|\" + CurveEvaluator.Slope(Curve.Standard, 0f) + \"|\" + CurveEvaluator.Slope(Curve.Standard, 1.5f);"),
        ("a standard run, at its ends and past them",
            "var run = new CurveSimulation(0, 100, 300, Curve.Standard);"
            + " return Runs.Read(run, 0) + \"|\" + Runs.Read(run, 0.1) + \"|\" + Runs.Read(run, 0.3) + \"|\" + Runs.Read(run, 0.45);"),
        ("a decelerating run that falls",
            "var run = new CurveSimulation(80, -20, 450, Curve.Decelerate);"
            + " return Runs.Read(run, 0.05) + \"|\" + Runs.Read(run, 0.2) + \"|\" + Runs.Read(run, 0.449);"),
        ("an accelerating run",
            "var run = new CurveSimulation(1, 2, 250, Curve.Accelerate);"
            + " return Runs.Read(run, 0.0625) + \"|\" + Runs.Read(run, 0.2);"),
        ("a linear run",
            $"var run = new CurveSimulation(0, 1, 1000, {Linear});"
            + " return Runs.Read(run, 0.25) + \"|\" + Runs.Read(run, 0.999);"),
        ("a run that overshoots its target",
            $"var run = new CurveSimulation(0, 10, 400, {Overshoot});"
            + " return Runs.Read(run, 0.15) + \"|\" + Runs.Read(run, 0.25) + \"|\" + Runs.Read(run, 0.4);"),
        ("a run that restarts",
            "var run = new CurveSimulation(0, 1, 200, Curve.Standard, AnimationRepeat.Restart);"
            + " return Runs.Read(run, 0.05) + \"|\" + Runs.Read(run, 0.25) + \"|\" + Runs.Read(run, 0.4) + \"|\" + Runs.Read(run, 1.33);"),
        ("a run that reverses",
            "var run = new CurveSimulation(0, 1, 200, Curve.Standard, AnimationRepeat.Reverse);"
            + " return Runs.Read(run, 0.05) + \"|\" + Runs.Read(run, 0.25) + \"|\" + Runs.Read(run, 0.4) + \"|\" + Runs.Read(run, 0.61);"),
        ("a run of no duration",
            "var run = new CurveSimulation(3, 7, 0, Curve.Standard);"
            + " return Runs.Read(run, 0) + \"|\" + Runs.Read(run, 1);"),
        ("a value whose target moves mid-run",
            "var value = new ValueAnimation(100, 0, Motion.State, AnimationRepeat.None, false, 0);"
            + " var before = Runs.Value(value, 100);"
            + " value.Retarget(40, null, Motion.State, AnimationRepeat.None, false, 100);"
            + " return before + \"|\" + Runs.Value(value, 100) + \"|\" + Runs.Value(value, 150)"
            + " + \"|\" + value.TakeEnd(150) + \"|\" + Runs.Value(value, 1000) + \"|\" + value.TakeEnd(1000) + \"|\" + value.TakeEnd(1000);"),
        ("Reduce Motion turned on mid-run",
            "var value = new ValueAnimation(1, 0, Motion.State, AnimationRepeat.None, false, 0);"
            + " var before = Runs.Value(value, 50);"
            + " value.Retarget(1, 0, Motion.State, AnimationRepeat.None, true, 60);"
            + " var repeating = new ValueAnimation(1, 0, Motion.State, AnimationRepeat.Reverse, false, 0);"
            + " repeating.Retarget(1, 0, Motion.State, AnimationRepeat.Reverse, true, 60);"
            + " return before + \"|\" + Runs.Value(value, 60) + \"|\" + value.TakeEnd(60) + \"|\" + Runs.Value(repeating, 60)"
            + " + \"|\" + repeating.TakeEnd(60);"),
        ("a repeat with nothing to move",
            "var still = new ValueAnimation(1, 1, Motion.State, AnimationRepeat.Restart, false, 0);"
            + " var instant = new ValueAnimation(1, 0, new MotionSpec(0, Curve.Standard), AnimationRepeat.Reverse, false, 0);"
            + " return Runs.Value(still, 50) + \"|\" + Runs.Value(instant, 50) + \"|\" + still.TakeEnd(50) + \"|\" + instant.TakeEnd(50);"),
        ("a value under Reduce Motion",
            "var value = new ValueAnimation(100, 0, Motion.State, AnimationRepeat.None, true, 0);"
            + " return Runs.Value(value, 0) + \"|\" + value.TakeEnd(0) + \"|\" + value.TakeEnd(16);"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASimulation_AnswersAsDotNetDoes(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(App, typeAnnotations, Cases);
}
