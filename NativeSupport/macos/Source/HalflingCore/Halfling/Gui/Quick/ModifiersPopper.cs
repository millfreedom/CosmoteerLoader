using System;

namespace Halfling.Gui.Quick;

/// <summary>
/// Implements the IDisposable interface which allows a number of modifiers to be popped at the end of a using(){...} block.
/// </summary>
public readonly struct ModifiersPopper(IQuickGui? quickGui, int count) : IDisposable
{
	private readonly IQuickGui? _quickGui = quickGui;

	private readonly int _count = count;

	public void PopModifiers()
	{
		_quickGui?.PopModifiers(_count);
	}

	void IDisposable.Dispose()
	{
		PopModifiers();
	}
}
