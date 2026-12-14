using System;

namespace CottonTrainer.Defense.Hooking;

[Flags]
public enum NativeShieldLeafQuality : uint
{
	None = 0u,
	Callsite = 1u,
	OwnerFrame = 2u,
	PlayerSystem = 4u,
	Type16 = 8u,
	LeafMember = 0x10u,
	BeforeMoves = 0x20u,
	AfterMoves = 0x40u,
	BeforePrimary = 0x80u,
	AfterPrimary = 0x100u,
	StableFrame = 0x200u,
	DiffComplete = 0x400u,
	SourceIdentity = 0x800u,
	OriginalOnce = 0x1000u,
	UniqueLeaf = 0x2000u,
	GuardScope = 0x4000u
}
