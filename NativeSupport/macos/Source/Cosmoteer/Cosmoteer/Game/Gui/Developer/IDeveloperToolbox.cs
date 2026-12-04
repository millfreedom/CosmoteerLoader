using System.Threading.Tasks;

namespace Cosmoteer.Game.Gui.Developer;

public interface IDeveloperToolbox
{
	bool IsActive { get; }

	bool SelfActive { get; set; }

	Task<bool> RequestClose()
	{
		return Task.FromResult(result: true);
	}
}
