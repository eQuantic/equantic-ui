namespace GameArithmetic.Kernels;

/// <summary>What a race computes, a stretch at a time: the cars, or the sound, from a fresh start.</summary>
public static class Workload
{
    /// <summary>Runs <paramref name="cars"/> cars written with vectors, and answers a sum of where they ended.</summary>
    public static double Vectors(int cars, int steps, double rate)
    {
        var ground = new Ground();
        var all = new List<VectorVehicle>();
        for (var i = 0; i < cars; i++) all.Add(new VectorVehicle(ground, i % 5 * 12.0 - 24.0, i / 5 * 14.0 - 21.0));
        for (var step = 0; step < steps; step++)
            for (var i = 0; i < cars; i++)
                all[i].Step(1.0 / rate, 0.7, Brake(step, i), 0.25 * Math.Sin(step * 0.002 + i));
        var sum = 0.0;
        foreach (var car in all) sum += car.Sum;
        return sum;
    }

    /// <summary>The same cars written with loose numbers.</summary>
    public static double Flat(int cars, int steps, double rate)
    {
        var ground = new Ground();
        var all = new List<FlatVehicle>();
        for (var i = 0; i < cars; i++) all.Add(new FlatVehicle(ground, i % 5 * 12.0 - 24.0, i / 5 * 14.0 - 21.0));
        for (var step = 0; step < steps; step++)
            for (var i = 0; i < cars; i++)
                all[i].Step(1.0 / rate, 0.7, Brake(step, i), 0.25 * Math.Sin(step * 0.002 + i));
        var sum = 0.0;
        foreach (var car in all) sum += car.Sum;
        return sum;
    }

    /// <summary>Blocks of 128 samples of an engine that revs up and down.</summary>
    public static double Voice(int blocks, double rate)
    {
        var voice = new EngineVoice(rate);
        var block = new double[128];
        for (var i = 0; i < blocks; i++)
        {
            var push = 0.5 + 0.5 * Math.Sin(i * 0.01);
            voice.Fill(block, 1200.0 + 5200.0 * push, push);
        }

        return voice.Sum;
    }

    private static double Brake(int step, int car) => (step + car * 37) % 2400 < 240 ? 0.6 : 0.0;
}
