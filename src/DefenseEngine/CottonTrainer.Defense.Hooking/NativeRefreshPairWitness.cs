namespace CottonTrainer.Defense.Hooking;

public sealed record NativeRefreshPairWitness(float?[] SourceCurrent, float?[] TargetCurrent, float?[] SourcePrevious, float?[] TargetPrevious, float?[] SourceVelocity, float?[] TargetVelocity, uint PoseFlags, uint VelocityModes)
{
	public string SourceVelocityMode => Mode(VelocityModes & 0xFF);

	public string TargetVelocityMode => Mode((VelocityModes >> 8) & 0xFF);

	private static string Mode(uint mode)
	{
		return mode switch
		{
			1u => "native_pose_pair", 
			2u => "original_velocity_table", 
			3u => "native_world_extra_sphere_pair", 
			_ => "unknown", 
		};
	}
}
