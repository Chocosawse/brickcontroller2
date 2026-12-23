namespace BrickController2.PlatformServices.Haptics
{
    /// <param name="Strength">Strength in the range of (0..1]</param>
    public readonly record struct HapticTick(int DurationMs, int PauseMs, float Strength);
}
