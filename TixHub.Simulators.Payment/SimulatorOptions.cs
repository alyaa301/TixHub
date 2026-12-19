namespace TixHub.Simulators.Payment;

internal sealed class SimulatorOptions
{
    public const string SectionName = "Simulator";

    public int MinDelayMs { get; set; } = 200;
    public int MaxDelayMs { get; set; } = 5000;
    public double DeclineRate { get; set; } = 0.10;
    public double ErrorRate { get; set; } = 0.10;
    public double TimeoutRate { get; set; } = 0.05;
    public int TimeoutSeconds { get; set; } = 35;
}