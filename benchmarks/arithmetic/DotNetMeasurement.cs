using System.Diagnostics;
using System.Text.Json;
using GameArithmetic.Pages;

namespace GameArithmetic;

/// <summary>Times the page's own kernels in .NET, by the plan the browsers follow (wwwroot/plan.json).</summary>
public static class DotNetMeasurement
{
    public static string Run(JsonElement plan)
    {
        var page = new KernelsPage();
        var cells = new List<object>();
        foreach (var kernel in plan.GetProperty("kernels").EnumerateArray())
        {
            var name = kernel.GetProperty("name").GetString()!;
            var runs = kernel.GetProperty("runs").GetString()!;
            var cars = kernel.GetProperty("cars").GetInt32();
            var count = kernel.GetProperty("count").GetInt32();
            var rate = kernel.GetProperty("rate").GetDouble();
            var warm = Stopwatch.StartNew();
            while (warm.ElapsedMilliseconds < plan.GetProperty("warmMs").GetInt32()) page.Run(runs, cars, count, rate);
            var repeats = plan.GetProperty("repeats").GetInt32();
            var times = new List<double>();
            var sum = 0.0;
            for (var round = 0; round < plan.GetProperty("rounds").GetInt32(); round++)
            {
                var started = Stopwatch.GetTimestamp();
                for (var repeat = 0; repeat < repeats; repeat++) sum = page.Run(runs, cars, count, rate);
                times.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds / repeats);
            }

            cells.Add(new { kernel = name, writer = "net", arrays = "typed", sum, times });
        }

        return JsonSerializer.Serialize(new { engine = $".NET {Environment.Version}", cells });
    }
}
