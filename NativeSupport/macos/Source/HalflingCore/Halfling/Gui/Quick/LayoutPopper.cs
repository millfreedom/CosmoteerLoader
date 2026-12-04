using System;

namespace Halfling.Gui.Quick;

/// <summary>
/// Implements the IDisposable interface which allows a layout section to be popped at the end of a using(){...} block.
/// </summary>
public class LayoutPopper : IDisposable
{
	/// <summary>
	/// A LayoutPopper that does nothing.
	/// </summary>
	public static readonly LayoutPopper NoOp = new LayoutPopper(null);

	private readonly IQuickGui? _quickGui;

	public LayoutPopper(IQuickGui? quickGui)
	{
		_quickGui = quickGui;
	}

	public void PopLayout()
	{
		_quickGui?.PopLayout();
	}

	void IDisposable.Dispose()
	{
		PopLayout();
	}
}
