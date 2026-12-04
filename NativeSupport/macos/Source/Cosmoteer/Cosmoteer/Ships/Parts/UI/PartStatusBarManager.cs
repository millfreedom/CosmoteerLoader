using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Tracks active UI status bars for a part.
/// </summary>
internal class PartStatusBarManager : IEnumerable<IPartUIStatusBar>, IEnumerable
{
	private List<IPartUIStatusBar>? _statusBars;

	public Part Part { get; }

	public PartStatusBarManager(Part part)
	{
		Part = part;
	}

	public void RegisterStatusBar(IPartUIStatusBar statusBar)
	{
		if (_statusBars == null)
		{
			_statusBars = new List<IPartUIStatusBar>();
		}
		_statusBars.Add(statusBar);
	}

	public void DeregisterStatusBar(IPartUIStatusBar statusBar)
	{
		bool removed = _statusBars.Remove(statusBar);
	}

	public IEnumerator<IPartUIStatusBar> GetEnumerator()
	{
		List<IPartUIStatusBar>.Enumerator? enumerator = _statusBars?.GetEnumerator();
		if (!enumerator.HasValue)
		{
			return Enumerable.Empty<IPartUIStatusBar>().GetEnumerator();
		}
		return enumerator.GetValueOrDefault();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}
}
