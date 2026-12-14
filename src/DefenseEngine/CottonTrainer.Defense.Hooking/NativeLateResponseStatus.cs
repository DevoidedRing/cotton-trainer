namespace CottonTrainer.Defense.Hooking;

public sealed record NativeLateResponseStatus(bool Bound, ulong Calls, ulong Rechecks, ulong Queries, ulong Commits, ulong Rejected, ulong Epoch, ulong Source, ulong Collision, ulong Selection, ulong BeforeState, ulong AfterState, ulong Side, ulong FrameThread, float? Remaining, uint Qualification, uint Reason, bool Active);
