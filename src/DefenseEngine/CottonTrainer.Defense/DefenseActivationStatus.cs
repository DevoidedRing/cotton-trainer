using System.Runtime.CompilerServices;
using System.Text;

namespace CottonTrainer.Defense;

public sealed record DefenseActivationStatus(uint RequestedMask, uint TargetMask, uint ObservedMask, uint ForegroundProcessId, string Gate, string ApplyResult, string? QuiescenceFailure)
{
	public string StatusLabel
	{
		get
		{
			if ((RequestedMask & 8) == 0)
			{
				return BaseStatusLabel;
			}
			return "NO_EVADE 提前翻滚（实验） · " + BaseStatusLabel;
		}
	}

	private string BaseStatusLabel
	{
		get
		{
			if (RequestedMask == 0)
			{
				return "自动防御未开启";
			}
			string result;
			switch (Gate)
			{
			case "player_not_ready":
				result = "自动防御已暂停：等待玩家状态";
				break;
			case "input_not_bound":
				result = "自动防御已暂停：等待输入绑定";
				break;
			case "player_changed":
			case "binding_changed":
				result = "自动防御已暂停：正在切换玩家";
				break;
			case "game_not_foreground":
				result = "自动防御已暂停：未识别到游戏前台窗口";
				break;
			default:
				result = ((!(ApplyResult == "target_unavailable")) ? ((!(ApplyResult == "quiescence_deferred")) ? ((!(ApplyResult == "active_callbacks_deferred")) ? ((ObservedMask == TargetMask) ? "自动防御运行中" : "自动防御等待启用：等待原生状态回执") : "自动防御等待启用：游戏回调忙碌") : "自动防御等待启用：游戏更新忙碌") : "自动防御已暂停：连接状态不可用");
				break;
			}
			return result;
		}
	}

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("RequestedMask = ");
		builder.Append(RequestedMask.ToString());
		builder.Append(", TargetMask = ");
		builder.Append(TargetMask.ToString());
		builder.Append(", ObservedMask = ");
		builder.Append(ObservedMask.ToString());
		builder.Append(", ForegroundProcessId = ");
		builder.Append(ForegroundProcessId.ToString());
		builder.Append(", Gate = ");
		builder.Append((object?)Gate);
		builder.Append(", ApplyResult = ");
		builder.Append((object?)ApplyResult);
		builder.Append(", QuiescenceFailure = ");
		builder.Append((object?)QuiescenceFailure);
		builder.Append(", StatusLabel = ");
		builder.Append((object?)StatusLabel);
		return true;
	}
}
