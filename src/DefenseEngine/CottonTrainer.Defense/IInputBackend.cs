namespace CottonTrainer.Defense;

public interface IInputBackend
{
	bool IsTargetForeground(int processId);

	bool IsKeyDown(int virtualKey);

	void KeyDown(int virtualKey);

	void KeyUp(int virtualKey);
}
