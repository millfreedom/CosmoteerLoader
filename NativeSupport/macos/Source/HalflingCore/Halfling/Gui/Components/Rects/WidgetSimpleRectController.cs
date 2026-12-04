using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Rects;

/// <summary>
/// When attached to a Widget, causes the Widget's ScreenRect to always match the rect provided by an IRectProvider.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetSimpleRectController : WidgetComponent
{
	private IRectProvider p_rectProvider;

	/// <summary>
	/// Gets or sets the IRectProvider to which the attached Widget's ScreenRect will be matched.
	/// </summary>
	public IRectProvider RectProvider
	{
		get
		{
			return p_rectProvider;
		}
		[MemberNotNull("p_rectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_rectProvider)
			{
				if (p_rectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedRectChanged);
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnProvidedRectChanged);
				RefreshWidgetScreenRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the position of the attached Widget should be forced back to the provided rect whenever it changes externally.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ForceOverride
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (IsActive)
			{
				if (field)
				{
					Widget.ScreenRectChanged += OnWidgetScreenRectChanged;
					RefreshWidgetScreenRect();
				}
				else
				{
					Widget.ScreenRectChanged -= OnWidgetScreenRectChanged;
				}
			}
		}
	} = true;

	/// <summary>
	/// Creates a new WidgetRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider to which the attached Widget's ScreenRect will be matched.</param>
	public WidgetSimpleRectController(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		RectProvider = rectProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetTextRenderer.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetSimpleRectController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		ForceOverride = other.ForceOverride;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		if (ForceOverride)
		{
			Widget.ScreenRectChanged += OnWidgetScreenRectChanged;
		}
		RefreshWidgetScreenRect();
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		if (ForceOverride)
		{
			Widget.ScreenRectChanged -= OnWidgetScreenRectChanged;
		}
	}

	/// <summary>
	/// Called when the Widget's ScreenRect property has changed so that we can force it back to match the provided ScreenRect.
	/// </summary>
	private void OnWidgetScreenRectChanged(object? sender, RectEventArgs e)
	{
		RefreshWidgetScreenRect();
	}

	/// <summary>
	/// Called when the rect provided by the RectProvider property has changed.
	/// </summary>
	private void OnProvidedRectChanged(object? sender, RectEventArgs e)
	{
		RefreshWidgetScreenRect();
	}

	/// <summary>
	/// If this component is active (it's enabled and it has an active widget), then set its Widget to the provided ScreenRect.
	/// </summary>
	private void RefreshWidgetScreenRect()
	{
		if (IsActive)
		{
			Widget.ScreenRect = RectProvider.ScreenRect;
		}
	}
}
