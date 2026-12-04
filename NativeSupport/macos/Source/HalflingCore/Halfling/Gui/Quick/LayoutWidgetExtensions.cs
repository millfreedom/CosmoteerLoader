using System;
using Halfling.Geometry;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains layout-type widget declaration extension methods for the IQuickGui interface.
/// </summary>
public static class LayoutWidgetExtensions
{
	/// <summary>
	/// Declares a LayoutBox widget in which other widgets may be declared.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="layoutAlgorithm">The layout algorithm used to automatically arrange the children in the LayoutBox, or null to not arrange the children.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the layout box.</returns>
	public static LayoutPopper LayoutBox(this IQuickGui gui, ILayoutAlgorithm? layoutAlgorithm, params IQuickWidgetModifier<LayoutBox<Widget, Widget>>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			LayoutBox<Widget, Widget> lb = gui.DeclareWidget(LayoutBoxType.Instance, modifiers);
			lb.Children.LayoutAlgorithm = layoutAlgorithm;
			return gui.PushLayout(lb.Children, lb.DockedChildren);
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(LayoutBoxType.Instance, out LayoutBox<Widget, Widget> _, modifiers);
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a layout region in which other widgets may be declared.
	/// By default, the layout region will automatically size itself and does not itself have any graphics.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="layoutAlgorithm">The layout algorithm used to automatically arrange the children in the LayoutRegion, or null to not arrange the children.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the layout region.</returns>
	public static LayoutPopper LayoutRegion(this IQuickGui gui, ILayoutAlgorithm? layoutAlgorithm, params IQuickWidgetModifier<LayoutBox<Widget, Widget>>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			LayoutBox<Widget, Widget> lb = gui.DeclareWidget(LayoutRegionType.Instance, modifiers);
			lb.Children.LayoutAlgorithm = layoutAlgorithm;
			return gui.PushLayout(lb.Children, lb.DockedChildren);
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(LayoutRegionType.Instance, out LayoutBox<Widget, Widget> _, modifiers);
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a ScrollBox widget in which other widgets may be declared.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="layoutAlgorithm">The layout algorithm used to automatically arrange the children in the ScrollBox, or null to not arrange the children.</param>
	/// <param name="scrollOffset">The current scroll location offset.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the scroll box.</returns>
	public static LayoutPopper ScrollBox(this IQuickGui gui, ILayoutAlgorithm? layoutAlgorithm, ref Vector2 scrollOffset, params IQuickWidgetModifier<ScrollBox<Widget>>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ScrollBox<Widget> sb2 = gui.DeclareWidget(ScrollBoxType.Instance, modifiers);
			sb2.Children.LayoutAlgorithm = layoutAlgorithm;
			sb2.HorizontalScrollBar.Value = scrollOffset.X;
			sb2.VerticalScrollBar.Value = scrollOffset.Y;
			return gui.PushLayout(sb2.Children, sb2.DockedChildren);
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(ScrollBoxType.Instance, out ScrollBox<Widget> sb, modifiers))
			{
				sb.HorizontalScrollBar.ClampValue();
				if (!sb.HorizontalScrollBar.Value.Equals(scrollOffset.X))
				{
					scrollOffset.X = sb.HorizontalScrollBar.Value;
					gui.InvalidateFutureRetrievals();
				}
				sb.VerticalScrollBar.ClampValue();
				if (!sb.VerticalScrollBar.Value.Equals(scrollOffset.Y))
				{
					scrollOffset.Y = sb.VerticalScrollBar.Value;
					gui.InvalidateFutureRetrievals();
				}
			}
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a ScrollBox widget in which other widgets may be declared.
	/// By default, the layout region does not itself have any graphics and only shows its scroll bars when needed.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="layoutAlgorithm">The layout algorithm used to automatically arrange the children in the ScrollRegion, or null to not arrange the children.</param>
	/// <param name="scrollOffset">The current scroll location offset.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>A LayoutPopper object that should be used within a using(){...} statement to automatically end the scroll box.</returns>
	public static LayoutPopper ScrollRegion(this IQuickGui gui, ILayoutAlgorithm? layoutAlgorithm, ref Vector2 scrollOffset, params IQuickWidgetModifier<ScrollBox<Widget>>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ScrollBox<Widget> sb2 = gui.DeclareWidget(ScrollRegionType.Instance, modifiers);
			sb2.Children.LayoutAlgorithm = layoutAlgorithm;
			sb2.HorizontalScrollBar.Value = scrollOffset.X;
			sb2.VerticalScrollBar.Value = scrollOffset.Y;
			return gui.PushLayout(sb2.Children, sb2.DockedChildren);
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(ScrollRegionType.Instance, out ScrollBox<Widget> sb, modifiers))
			{
				sb.HorizontalScrollBar.ClampValue();
				if (!sb.HorizontalScrollBar.Value.Equals(scrollOffset.X))
				{
					scrollOffset.X = sb.HorizontalScrollBar.Value;
					gui.InvalidateFutureRetrievals();
				}
				sb.VerticalScrollBar.ClampValue();
				if (!sb.VerticalScrollBar.Value.Equals(scrollOffset.Y))
				{
					scrollOffset.Y = sb.VerticalScrollBar.Value;
					gui.InvalidateFutureRetrievals();
				}
			}
			return LayoutPopper.NoOp;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}
}
