using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Graphics;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// A widget component that renders a text selection highlight behind selected text.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTextSelectionRenderer : WidgetComponent
{
	private bool _needsRefresh;

	private WidgetTextRenderer p_textRenderer;

	private TextSelectionProvider p_selectionProvider;

	/// <summary>
	/// Gets or sets the TextRenderer behind which the selection highlight will be rendered.
	/// </summary>
	public WidgetTextRenderer TextRenderer
	{
		get
		{
			return p_textRenderer;
		}
		[MemberNotNull("p_textRenderer")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_textRenderer)
			{
				if (p_textRenderer != null)
				{
					WeakEventHandler.Unsubscribe<WidgetTextRenderer, EventArgs>(p_textRenderer, "TextGeometryChanged", OnTextGeometryChanged);
				}
				p_textRenderer = value;
				WeakEventHandler.Subscribe<WidgetTextRenderer, EventArgs>(p_textRenderer, "TextGeometryChanged", OnTextGeometryChanged);
				OnTextGeometryChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets the TextSelectionProvider that provides the range of text that is selected.
	/// </summary>
	public TextSelectionProvider SelectionProvider
	{
		get
		{
			return p_selectionProvider;
		}
		[MemberNotNull("p_selectionProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_selectionProvider)
			{
				if (p_selectionProvider != null)
				{
					WeakEventHandler.Unsubscribe<TextSelectionProvider, TextSelectionEventArgs>(p_selectionProvider, "SelectionChanged", OnSelectionChanged);
				}
				p_selectionProvider = value;
				WeakEventHandler.Subscribe<TextSelectionProvider, TextSelectionEventArgs>(p_selectionProvider, "SelectionChanged", OnSelectionChanged);
				OnSelectionChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets the color of the highlight to show behind the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color HighlightColor
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				SetNeedsRefresh();
			}
		}
	} = Color.Gray;

	/// <summary>
	/// Gets or sets whether the selection highlight is clipped to the TextRenderer's region.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool Clip
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshClipper();
			}
		}
	}

	/// <summary>
	/// Creates a new WidgetTextSelectionRenderer.
	/// </summary>
	/// <param name="textRenderer">TextRenderer behind which the selection highlight will be rendered.</param>
	/// <param name="selectionProvider">WidgetTextSelector that provides the range of text that is selected.</param>
	public WidgetTextSelectionRenderer(WidgetTextRenderer textRenderer, TextSelectionProvider selectionProvider)
	{
		if (textRenderer == null)
		{
			throw new ArgumentNullException("textRenderer");
		}
		if (selectionProvider == null)
		{
			throw new ArgumentNullException("selectionProvider");
		}
		TextRenderer = textRenderer;
		SelectionProvider = selectionProvider;
		SetNeedsRefresh();
	}

	/// <summary>
	/// Copies settings from the specified WidgetTextSelectionRenderer.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetTextSelectionRenderer other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		HighlightColor = other.HighlightColor;
		Clip = other.Clip;
	}

	/// <summary>
	/// Called when the text geometry has changed.
	/// </summary>
	private void OnTextGeometryChanged(object? sender, EventArgs? e)
	{
		SetNeedsRefresh();
	}

	/// <summary>
	/// Called when the selection range has changed.
	/// </summary>
	private void OnSelectionChanged(object? sender, TextSelectionEventArgs? e)
	{
		SetNeedsRefresh();
	}

	/// <summary>
	/// Causes the render list to be refreshed before the next gui draw.
	/// </summary>
	private void SetNeedsRefresh()
	{
		if (!_needsRefresh)
		{
			_needsRefresh = true;
			AddOneTimePreGuiDrawCallback(OnRefresh, onlyWhenActive: true, 600);
		}
	}

	/// <summary>
	/// Regenerates the render list based on the current text and settings.
	/// </summary>
	private void OnRefresh()
	{
		if (!_needsRefresh)
		{
			return;
		}
		_renderNode.Clear();
		if (SelectionProvider.TryGetSelectedCharacterRange(out var lowIndex, out var highIndex))
		{
			QuadListNode qln = new QuadListNode();
			Rect prevRect = Rect.Zero;
			for (int i = lowIndex; i <= highIndex; i++)
			{
				Rect rect = TextRenderer.GetCharRect(i);
				if (prevRect.Y.Equals(rect.Y) && prevRect.Height.Equals(rect.Height) && prevRect.Right < rect.Left)
				{
					rect.Left = prevRect.Right;
				}
				Quad quad = new Quad(rect, HighlightColor);
				qln.Add(quad);
				prevRect = rect;
			}
			_renderNode.Add(qln);
		}
		RefreshClipper();
		_needsRefresh = false;
	}

	/// <summary>
	/// Refreshes the clipper depending on the TextRenderer's RectProvider and the Clip property.
	/// </summary>
	private void RefreshClipper()
	{
		if (Clip)
		{
			_renderNode.Clipper = TextRenderer.RectProvider.ScreenRect;
		}
		else
		{
			_renderNode.Clipper = null;
		}
	}
}
