namespace Tunix.Connect.Core;

public enum RecoveryPhase { Checking, Healthy, Retrying, AttentionRequired, Suspended }

public sealed record RecoverySnapshot(RecoveryPhase Phase, int Failures, TimeSpan NextCheck, bool SaveWarning);

// Each observation must belong to the current generation of network state.
// The desktop cancels stale measurements; this class independently rejects them.
public sealed class RecoveryPolicy
{
    public long Generation { get; private set; }
    private int failures;
    private bool suspended;
    public RecoverySnapshot Current { get; private set; } =
        new(RecoveryPhase.Checking, 0, TimeSpan.FromSeconds(1), false);

    public long Invalidate(bool suspend = false)
    {
        Generation++;
        suspended = suspend;
        Current = new(suspend ? RecoveryPhase.Suspended : RecoveryPhase.Checking,
            failures, suspend ? Timeout.InfiniteTimeSpan : TimeSpan.FromSeconds(1), Current.SaveWarning);
        return Generation;
    }

    // A failed measurement is uncertainty, not an established outage, but repeated uncertainty warrants a save warning.
    public bool ObserveUnknown(long generation) => Observe(generation, false);

    public bool Observe(long generation, bool networkReady)
    {
        if (generation != Generation || suspended) return false;
        failures = networkReady ? 0 : Math.Min(failures + 1, 6);
        var seconds = failures switch { 0 => 15, 1 => 3, 2 => 6, 3 => 12, 4 => 24, 5 => 48, _ => 60 };
        Current = new(failures == 0 ? RecoveryPhase.Healthy :
            failures >= 3 ? RecoveryPhase.AttentionRequired : RecoveryPhase.Retrying,
            failures, TimeSpan.FromSeconds(seconds), failures >= 2);
        return true;
    }
}
