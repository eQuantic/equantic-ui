// Written by singles.py from Kernels/Workload.cs. Change that file, then run it.
namespace GameArithmetic.Singles;

/// <summary>What a race computes, a stretch at a time: the cars, or the sound, from a fresh start.</summary>
public static class WorkloadF
{
    /// <summary>Runs <paramref name="cars"/> cars written with vectors, and answers a sum of where they ended.</summary>
    public static float Vectors(int cars, int steps, float rate)
    {
        var ground = new GroundF();
        var all = new List<VectorVehicleF>();
        for (var i = 0; i < cars; i++) all.Add(new VectorVehicleF(ground, i % 5 * 12.0f - 24.0f, i / 5 * 14.0f - 21.0f));
        for (var step = 0; step < steps; step++)
            for (var i = 0; i < cars; i++)
                all[i].Step(1.0f / rate, 0.7f, Brake(step, i), 0.25f * MathF.Sin(step * 0.002f + i));
        var sum = 0.0f;
        foreach (var car in all) sum += car.Sum;
        return sum;
    }

    /// <summary>The same cars written with loose numbers.</summary>
    public static float Flat(int cars, int steps, float rate)
    {
        var ground = new GroundF();
        var all = new List<FlatVehicleF>();
        for (var i = 0; i < cars; i++) all.Add(new FlatVehicleF(ground, i % 5 * 12.0f - 24.0f, i / 5 * 14.0f - 21.0f));
        for (var step = 0; step < steps; step++)
            for (var i = 0; i < cars; i++)
                all[i].Step(1.0f / rate, 0.7f, Brake(step, i), 0.25f * MathF.Sin(step * 0.002f + i));
        var sum = 0.0f;
        foreach (var car in all) sum += car.Sum;
        return sum;
    }

    /// <summary>Blocks of 128 samples of an engine that revs up and down.</summary>
    public static float Voice(int blocks, float rate)
    {
        var voice = new EngineVoiceF(rate);
        var block = new float[128];
        for (var i = 0; i < blocks; i++)
        {
            var push = 0.5f + 0.5f * MathF.Sin(i * 0.01f);
            voice.Fill(block, 1200.0f + 5200.0f * push, push);
        }

        return voice.Sum;
    }

    private static float Brake(int step, int car) => (step + car * 37) % 2400 < 240 ? 0.6f : 0.0f;
}
