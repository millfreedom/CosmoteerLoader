using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Base class for part components that draw progress bars under part health bars.
/// </summary>
internal abstract class BasePartProgressBar : OperationalPartComponent, IPartUIStatusBar
{
	private IPartComponentValue? _showProgressFor;

	public new BasePartProgressBarRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BasePartProgressBarRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value of the progress bar as a number between 0 and 1.
	/// </summary>
	public float Value
	{
		get
		{
			float min = Rules.ValueRange.Min.GetValue(Part, 1f);
			float max = Rules.ValueRange.Max.GetValue(Part, 1f);
			if (Rules.Invert)
			{
				return 1f - Mathx.InverseLerp(min, max, _showProgressFor.Value);
			}
			return Mathx.InverseLerp(min, max, _showProgressFor.Value);
		}
	}

	float IPartUIStatusBar.StatusBarHeight => Rules.Height;

	protected BasePartProgressBar(BasePartProgressBarRules rules)
		: base(rules)
	{
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_showProgressFor, "ShowProgressFor");
	}

	public abstract void DrawUIStatusBar(Rect uiRect);

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_showProgressFor = part.GetComponent<IPartComponentValue>(Rules.ShowProgressFor);
		OnAddedToPart3(part);
	}

	protected virtual void OnAddedToPart3(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_showProgressFor = null;
		OnRemovedFromPart3(part);
	}

	protected virtual void OnRemovedFromPart3(Part part)
	{
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		Part.StatusBars.RegisterStatusBar(this);
		OnOperational2();
	}

	protected virtual void OnOperational2()
	{
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		Part.StatusBars.DeregisterStatusBar(this);
		OnNonOperational2();
	}

	protected virtual void OnNonOperational2()
	{
	}
}
