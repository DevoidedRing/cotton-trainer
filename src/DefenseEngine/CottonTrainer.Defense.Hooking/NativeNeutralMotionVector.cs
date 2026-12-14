using System.Runtime.CompilerServices;
using System.Text;

namespace CottonTrainer.Defense.Hooking;

public sealed record NativeNeutralMotionVector(float?[] Values, uint[] RawBits)
{
	public float? this[int index] => Values[index];

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Values = ");
		builder.Append(Values);
		builder.Append(", RawBits = ");
		builder.Append(RawBits);
		return true;
	}
}
