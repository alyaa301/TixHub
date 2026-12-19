namespace TixHub.Simulators.Messaging;

internal sealed class SimulatorOptions
{
    public const string SectionName = "Simulator";

    public int MinDelayMs { get; set; } = 100;
    public int MaxDelayMs { get; set; } = 3000;
    public double FailureRate { get; set; } = 0.10;
}