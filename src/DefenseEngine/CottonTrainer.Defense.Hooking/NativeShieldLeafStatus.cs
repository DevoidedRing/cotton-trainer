using System.Collections.Generic;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeShieldLeafStatus(bool Bound, ulong PublishedWrites, ulong ReservationTickets, ulong NativeOverwrites, int Capacity, ulong ReadTicket, IReadOnlyList<NativeShieldLeafRecord> Records, ulong ReaderOverwritten, uint Dropped, bool ReadUnstable = false, ulong Malformed = 0uL);
