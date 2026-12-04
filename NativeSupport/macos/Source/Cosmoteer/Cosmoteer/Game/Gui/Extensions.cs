using System;
using System.Threading.Tasks;
using Cosmoteer.Input;
using Halfling;
using Halfling.Async;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Input;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Contains gui-related extension methods.
/// </summary>
internal static class Extensions
{
	/// <summary>
	/// Calls the specified handler before every GUI input operation while this widget is active.
	/// </summary>
	public static void BeforeInputWhileActive(this Widget widget, EventHandler<EventArgs> handler)
	{
		widget.Activated += delegate
		{
			widget.BeforeFrameInput += handler;
		};
		widget.Deactivated += delegate
		{
			widget.BeforeFrameInput -= handler;
		};
		if (widget.IsActive)
		{
			widget.BeforeFrameInput += handler;
		}
	}

	/// <summary>
	/// Calls the specified handler after every GUI input operation while this widget is active.
	/// </summary>
	public static void AfterInputWhileActive(this Widget widget, EventHandler<EventArgs> handler)
	{
		widget.Activated += delegate
		{
			widget.AfterFrameInput += handler;
		};
		widget.Deactivated += delegate
		{
			widget.AfterFrameInput -= handler;
		};
		if (widget.IsActive)
		{
			widget.AfterFrameInput += handler;
		}
	}

	/// <summary>
	/// Calls the specified handler before every GUI input operation while this widget is focused.
	/// </summary>
	public static void BeforeInputWhileFocused(this TextEditField widget, EventHandler<EventArgs> handler)
	{
		widget.FocusController.Focused += delegate
		{
			widget.BeforeFrameInput += handler;
		};
		widget.FocusController.Defocused += delegate
		{
			widget.BeforeFrameInput -= handler;
		};
		if (widget.FocusController.IsFocused)
		{
			widget.BeforeFrameInput += handler;
		}
	}

	/// <summary>
	/// Calls the specified handler after every GUI input operation while this widget is focused.
	/// </summary>
	public static void AfterInputWhileFocused(this TextEditField widget, EventHandler<EventArgs> handler)
	{
		widget.FocusController.Focused += delegate
		{
			widget.AfterFrameInput += handler;
		};
		widget.FocusController.Defocused += delegate
		{
			widget.AfterFrameInput -= handler;
		};
		if (widget.FocusController.IsFocused)
		{
			widget.AfterFrameInput += handler;
		}
	}

	/// <summary>
	/// Calls the specified handler before every GUI draw operation while this widget is active.
	/// </summary>
	public static void BeforeDrawWhileActive(this Widget widget, EventHandler<EventArgs> handler)
	{
		widget.Activated += delegate
		{
			widget.BeforeFrameDraw += handler;
		};
		widget.Deactivated += delegate
		{
			widget.BeforeFrameDraw -= handler;
		};
		if (widget.IsActive)
		{
			widget.BeforeFrameDraw += handler;
		}
	}

	/// <summary>
	/// Calls the specified handler before every GUI draw operation while this widget is active.
	/// </summary>
	public static void AfterDrawWhileActive(this Widget widget, EventHandler<EventArgs> handler)
	{
		widget.Activated += delegate
		{
			widget.AfterFrameDraw += handler;
		};
		widget.Deactivated += delegate
		{
			widget.AfterFrameDraw -= handler;
		};
		if (widget.IsActive)
		{
			widget.AfterFrameDraw += handler;
		}
	}

	/// <summary>
	/// Fades in this widget over the specified number of seconds.
	/// </summary>
	public static async Task FadeIn(this Widget w, Time duration)
	{
		Time startTime = App.Clock.Time;
		Time endTime = startTime + duration;
		while (App.Clock.Time < endTime)
		{
			Color c = w.RenderSettings.ColorScale;
			c.A = Mathx.InverseLerp(startTime, endTime, App.Clock.Time);
			w.RenderSettings.ColorScale = c;
			await Until.Event((EventHandler<EventArgs> eh) =>
			{
				w.BeforeFrameDraw += eh;
			}, (EventHandler<EventArgs> eh) =>
			{
				w.BeforeFrameDraw -= eh;
			});
		}
		Color c2 = w.RenderSettings.ColorScale;
		c2.A = 1f;
		w.RenderSettings.ColorScale = c2;
	}

	/// <summary>
	/// Fades out this widget over the specified number of seconds.
	/// </summary>
	public static async Task FadeOut(this Widget w, Time duration)
	{
		Time startTime = App.Clock.Time;
		Time endTime = startTime + duration;
		while (App.Clock.Time < endTime)
		{
			Color c = w.RenderSettings.ColorScale;
			c.A = Mathx.InverseLerp(endTime, startTime, App.Clock.Time);
			w.RenderSettings.ColorScale = c;
			await Until.Event((EventHandler<EventArgs> eh) =>
			{
				w.BeforeFrameDraw += eh;
			}, (EventHandler<EventArgs> eh) =>
			{
				w.BeforeFrameDraw -= eh;
			});
		}
		Color c2 = w.RenderSettings.ColorScale;
		c2.A = 0f;
		w.RenderSettings.ColorScale = c2;
	}

	/// <summary>
	/// Removes this widget from its parent.
	/// </summary>
	public static void Unparent(this Widget w)
	{
		IWidgetParent parent = w.Parent;
		if (!(parent is WidgetChildren<Widget> wc))
		{
			if (!(parent is WidgetChildren<WindowBox> wc2))
			{
				if (!(parent is WidgetSingleChild<Widget> wsc))
				{
					throw new InvalidOperationException("Unable to remove widget from parent.");
				}
				wsc.Child = null;
			}
			else
			{
				wc2.Remove((WindowBox)w);
			}
		}
		else
		{
			wc.Remove(w);
		}
	}

	/// <summary>
	/// Configures this widget to automatically defocus itself when the enter key is pressed.
	/// </summary>
	public static void ConfigureEnterDefocus(this TextEditField field)
	{
		field.AfterInputWhileFocused(delegate
		{
			IInputFilter inputFilter = App.Input.InputFilter;
			App.Input.InputFilter = null;
			bool wasPressed = Inputs.General.Confirm.WasPressed;
			App.Input.InputFilter = inputFilter;
			if (wasPressed)
			{
				field.FocusController.RelinquishFocus();
			}
		});
	}
}
