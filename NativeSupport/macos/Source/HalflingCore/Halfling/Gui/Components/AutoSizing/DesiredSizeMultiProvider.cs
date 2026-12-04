using System;
using System.Collections.Generic;
using Halfling.Events;

namespace Halfling.Gui.Components.AutoSizing;

/// <summary>
/// Implements the IDesiredSizeProvider interface by combining together the sizes of
/// multiple other IDesiredSizeProvider objects. By default the sizes will be summed together.
/// </summary>
public class DesiredSizeMultiProvider : IDesiredSizeProvider
{
	private readonly IDesiredSizeProvider[] _providers;

	private readonly DesiredSizeMultiOperation _widthOperation;

	private readonly DesiredSizeMultiOperation _heightOperation;

	private bool _needsRefreshWidth = true;

	private bool _needsRefreshHeight = true;

	/// <summary>
	/// Gets the desired screen-relative width of the widget.
	/// </summary>
	public float DesiredScreenWidth
	{
		get
		{
			if (_needsRefreshWidth)
			{
				field = CombineDesiredSizes(_widthOperation, GetWidths());
				_needsRefreshWidth = false;
			}
			return field;
		}
	}

	/// <summary>
	/// Gets the desired screen-relative height of the widget.
	/// </summary>
	public float DesiredScreenHeight
	{
		get
		{
			if (_needsRefreshHeight)
			{
				field = CombineDesiredSizes(_heightOperation, GetHeights());
				_needsRefreshHeight = false;
			}
			return field;
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	public event EventHandler<EventArgs>? DesiredScreenWidthPotentiallyChanged;

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	public event EventHandler<EventArgs>? DesiredScreenHeightPotentiallyChanged;

	/// <summary>
	/// Creates a new DesiredSizeMultiProvider that combines together the desired sizes of the specified objects.
	/// </summary>
	public DesiredSizeMultiProvider(DesiredSizeMultiOperation operation, params IDesiredSizeProvider[] providers)
		: this(operation, operation, providers)
	{
	}

	/// <summary>
	/// Creates a new DesiredSizeMultiProvider that combines together the desired sizes of the specified objects.
	/// </summary>
	public DesiredSizeMultiProvider(DesiredSizeMultiOperation widthOperation, DesiredSizeMultiOperation heightOperation, params IDesiredSizeProvider[] providers)
	{
		if (providers == null)
		{
			throw new ArgumentNullException("providers");
		}
		_widthOperation = widthOperation;
		_heightOperation = heightOperation;
		_providers = (IDesiredSizeProvider[])providers.Clone();
		for (int i = 0; i < _providers.Length; i++)
		{
			IDesiredSizeProvider dsp = _providers[i];
			WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(dsp, "DesiredScreenWidthPotentiallyChanged", OnDesiredScreenWidthPotentiallyChanged);
			WeakEventHandler.Subscribe<IDesiredSizeProvider, EventArgs>(dsp, "DesiredScreenHeightPotentiallyChanged", OnDesiredScreenHeightPotentiallyChanged);
		}
	}

	/// <summary>
	/// Called when the desired width of one of the child providers objects is changed.
	/// </summary>
	private void OnDesiredScreenWidthPotentiallyChanged(object? sender, EventArgs e)
	{
		_needsRefreshWidth = true;
		DesiredScreenWidthPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the desired height of one of the child providers objects is changed.
	/// </summary>
	private void OnDesiredScreenHeightPotentiallyChanged(object? sender, EventArgs e)
	{
		_needsRefreshHeight = true;
		DesiredScreenHeightPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Returns all of the desired widths of the sub-providers.
	/// </summary>
	private IEnumerable<float> GetWidths()
	{
		IDesiredSizeProvider[] providers = _providers;
		foreach (IDesiredSizeProvider dsp in providers)
		{
			yield return dsp.DesiredScreenWidth;
		}
	}

	/// <summary>
	/// Returns all of the desired heights of the sub-providers.
	/// </summary>
	private IEnumerable<float> GetHeights()
	{
		IDesiredSizeProvider[] providers = _providers;
		foreach (IDesiredSizeProvider dsp in providers)
		{
			yield return dsp.DesiredScreenHeight;
		}
	}

	/// <summary>
	/// Returns the result of combining the specified array of sizes using the specified operation.
	/// </summary>
	private static float CombineDesiredSizes(DesiredSizeMultiOperation operation, IEnumerable<float> sizes)
	{
		switch (operation)
		{
		case DesiredSizeMultiOperation.Add:
		{
			float total = 0f;
			{
				foreach (float size3 in sizes)
				{
					total += size3;
				}
				return total;
			}
		}
		case DesiredSizeMultiOperation.Max:
		{
			float max = float.MinValue;
			{
				foreach (float size2 in sizes)
				{
					max = Mathx.Max(max, size2);
				}
				return max;
			}
		}
		case DesiredSizeMultiOperation.Min:
		{
			float min = float.MaxValue;
			{
				foreach (float size in sizes)
				{
					min = Mathx.Min(min, size);
				}
				return min;
			}
		}
		default:
			throw new NotSupportedException($"Unknown DesiredSizeMultiOperation '{operation}'.");
		}
	}
}
