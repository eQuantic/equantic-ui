using eQuantic.UI.Primitives;
using GameArithmetic.Kernels;
using GameArithmetic.Singles;

namespace GameArithmetic.Pages;

/// <summary>
/// The page whose module carries the kernels to the browser, as any page carries the code it reaches. The
/// measurement calls <see cref="Run"/> from outside, so what is timed is what an app would run.
/// </summary>
[Page("/")]
public class KernelsPage : StatelessComponent
{
    /// <summary>Runs one kernel from a fresh start: <paramref name="count"/> steps, or blocks of sound.</summary>
    public double Run(string kernel, int cars, int count, double rate) => kernel switch
    {
        "vectors" => Workload.Vectors(cars, count, rate),
        "vectors-float" => WorkloadF.Vectors(cars, count, (float)rate),
        "flat" => Workload.Flat(cars, count, rate),
        "flat-float" => WorkloadF.Flat(cars, count, (float)rate),
        "voice" => Workload.Voice(count, rate),
        "voice-float" => WorkloadF.Voice(count, (float)rate),
        _ => throw new ArgumentException($"No kernel named {kernel}."),
    };

    public override VisualNode Build(ComponentContext context) => Text("The kernels of a game, for measure.html to run.");
}
