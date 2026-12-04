using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Graphics;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// A widget component that renders a text caret at the text insertion caret's location.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTextCaretRenderer : WidgetComponent
{
	/// <summary>
	/// A render tree node that renders the text caret.
	/// </summary>
	private class CaretRectRenderNode : BaseDynamicOnlyRenderTreeLeafNode<CaretRectRenderNode>
	{
		private readonly WidgetTextCaretRenderer _renderer;

		private Time _blinkStart;

		private Rect _rect;

		/// <summary>
		/// Creates a new CaretRectRenderNode.
		/// </summary>
		public CaretRectRenderNode(WidgetTextCaretRenderer renderer)
		{
			_renderer = renderer;
			ResetBlinkTimer();
		}

		/// <summary>
		/// Sets the rect on which the caret will be rendered.
		/// </summary>
		public void SetRect(Rect r)
		{
			_rect = r;
			InvokeBatchingInvalidated();
		}

		/// <summary>
		/// Resets the blink timer.
		/// </summary>
		public void ResetBlinkTimer()
		{
			_blinkStart = App.Clock.Time;
		}

		/// <summary>
		/// Returns a new clone of this node.
		/// </summary>
		public override CaretRectRenderNode Clone()
		{
			throw new NotSupportedException();
		}

		/// <summary>
		/// Renders this node dynamically without any batching.
		/// </summary>
		protected override void DrawDynamic(GraphicsManager gfx, Color vertexColorScale)
		{
			float halfBlink = _renderer.BlinkInterval / 2f;
			if (Mathx.Blink(App.Clock.Time - _blinkStart, halfBlink, halfBlink) > 0.5f)
			{
				Color c = _renderer.CaretColor * vertexColorScale;
				gfx.SetToMaterial(null);
				gfx.Draw<Quad>(new Quad(_rect, c));
			}
		}

		/// <summary>
		/// Returns the bounding rectangle of this leaf node given the specified render settings.
		/// Returns null if there are no computable bounds and it should be assumed that this
		/// leaf node renders to the entire screen.
		/// </summary>
		protected override Rect? GetBounds(RenderTreeRoot.InternalRenderSettings renderSettings)
		{
			return renderSettings.Transform.TransformRect(in _rect);
		}
	}

	private readonly CaretRectRenderNode _caretNode;

	private bool _needsRefresh;

	private WidgetTextRenderer p_textRenderer;

	private TextSelectionProvider p_selectionProvider;

	/// <summary>
	/// Gets or sets the TextRenderer on top of which the text caret will be rendered.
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
	/// Gets or sets the TextSelectionProvider that provides where the text caret is located.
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
	/// Gets or sets the color of the text caret.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color CaretColor { get; set; } = Color.Black;

	/// <summary>
	/// Gets or sets the width of the text caret.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float CaretWidth
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				SetNeedsRefresh();
			}
		}
	} = 2f;

	/// <summary>
	/// Gets or sets the amount of time between each blink of the caret.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Time BlinkInterval { get; set; } = 1f;

	/// <summary>
	/// Gets or sets whether the text caret is clipped to the TextRenderer's region.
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
	/// Creates a new WidgetTextCaretRenderer.
	/// </summary>
	/// <param name="textRenderer">TextRenderer on top of which the text caret will be rendered.</param>
	/// <param name="selectionProvider">WidgetTextSelector that provides where the text caret is located.</param>
	public WidgetTextCaretRenderer(WidgetTextRenderer textRenderer, TextSelectionProvider selectionProvider)
	{
		if (textRenderer == null)
		{
			throw new ArgumentNullException("textRenderer");
		}
		if (selectionProvider == null)
		{
			throw new ArgumentNullException("selectionProvider");
		}
		_caretNode = new CaretRectRenderNode(this);
		_renderNode.Add(_caretNode);
		TextRenderer = textRenderer;
		SelectionProvider = selectionProvider;
		SetNeedsRefresh();
	}

	/// <summary>
	/// Copies settings from the specified WidgetTextCaretRenderer.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetTextCaretRenderer other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		CaretColor = other.CaretColor;
		CaretWidth = other.CaretWidth;
		BlinkInterval = other.BlinkInterval;
		Clip = other.Clip;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		_caretNode.ResetBlinkTimer();
	}

	/// <summary>
	/// Called when the text geometry has changed.
	/// </summary>
	private void OnTextGeometryChanged(object? sender, EventArgs? e)
	{
		SetNeedsRefresh();
		RefreshClipper();
	}

	/// <summary>
	/// Called when the selection range has changed.
	/// </summary>
	private void OnSelectionChanged(object? sender, TextSelectionEventArgs? e)
	{
		SetNeedsRefresh();
		_caretNode.ResetBlinkTimer();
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
	/// Recomputes the caret's rect.
	/// </summary>
	private void OnRefresh()
	{
		if (_needsRefresh)
		{
			Rect r = TextRenderer.GetCaretRect(SelectionProvider.SelectionEnd);
			r.Width = CaretWidth;
			_caretNode.SetRect(r);
			_needsRefresh = false;
		}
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
