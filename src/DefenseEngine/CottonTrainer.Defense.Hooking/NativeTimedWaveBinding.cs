namespace CottonTrainer.Defense.Hooking;

public sealed record NativeTimedWaveBinding(ulong Service, ulong BankUpdate, ulong BankBlocked, ulong ScriptVtable, ulong GroupedGlobal, ulong Periodic, ulong ScriptType, ulong EmitterType, ulong TimerVtable, ulong CreatureHandle, ulong RequestConstructor);
