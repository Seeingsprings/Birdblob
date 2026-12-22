namespace Birdblob.Windows;

internal sealed class BirdFall(double height)
{
    private const double Step = 1d / 120;
    private double remaining, velocity;
    public double Height { get; private set; } = Math.Max(0, height);
    public double FirstReboundPeak { get; private set; }
    public int Impacts { get; private set; }
    public bool Settled { get; private set; } = height <= 0;

    public void Advance(double seconds, double strength, double bounce)
    {
        if (Settled) return;
        remaining += Math.Clamp(seconds, 0, .1);
        var acceleration = 400 + Math.Clamp(strength, 0, 1) * 1600;
        var elasticity = Math.Clamp(bounce, 0, 1) * .4;
        while (remaining + 1e-10 >= Step && !Settled)
        {
            remaining = Math.Max(0, remaining - Step);
            velocity = Math.Min(1500, velocity + acceleration * Step);
            Height -= velocity * Step;
            if (Height > 0)
            {
                if (Impacts == 1) FirstReboundPeak = Math.Max(FirstReboundPeak, Height);
                continue;
            }
            Height = 0; Impacts++;
            velocity = -Math.Abs(velocity) * elasticity;
            if (Math.Abs(velocity) < 35 || Impacts >= 3)
            {
                velocity = remaining = 0;
                Settled = true;
            }
        }
    }
}
