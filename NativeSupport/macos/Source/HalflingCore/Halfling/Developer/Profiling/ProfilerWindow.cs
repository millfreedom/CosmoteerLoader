using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Gui.Quick.WidgetTypes;

namespace Halfling.Developer.Profiling;

/// <summary>
/// Displays real-time results from the Profiler class.
/// </summary>
public class ProfilerWindow : QuickWindowBox
{
	/// <summary>
	/// Displays a single profile sample.
	/// </summary>
	private class SampleWidget : Widget
	{
		/// <summary>
		/// Represents the quick-mode type for SampleWidget.
		/// </summary>
		private class QuickType : IQuickWidgetType<SampleWidget>
		{
			public static readonly QuickType Instance = new QuickType();

			private QuickType()
			{
			}

			public SampleWidget Create()
			{
				return new SampleWidget();
			}
		}

		private readonly Button _expandButton;

		private string _text = "";

		private Color _color;

		private float _percentStartTime;

		private float _percentDuration;

		/// <summary>
		/// Creates a new SampleWidget.
		/// </summary>
		private SampleWidget()
		{
			Height = 24f;
			_expandButton = new Button();
			_expandButton.Rect = new Rect(0f, 0f, 24f, 24f);
			_expandButton.StateNormalNineSlice.Flags = NineSliceFlags.Center;
			_expandButton.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
			_expandButton.StatePressedNineSlice.Flags = NineSliceFlags.Center;
			_expandButton.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
			Components.Add(new WidgetSingleChild<Button>(this, _expandButton));
			Components.Add(new WidgetDelegatedRenderer(OnRenderBar, this));
		}

		/// <summary>
		/// Called when this SampleWidget should render its text and colored bar.
		/// </summary>
		private void OnRenderBar(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			uiScreenRect.Left += _expandButton.Right;
			float width = uiScreenRect.Width;
			Vector2 textLoc = uiScreenRect.TopLeftCorner;
			uiScreenRect.Left += width * _percentStartTime / 100f;
			uiScreenRect.Width = width * _percentDuration / 100f;
			Font.Default.DrawText(gfx, _text, textLoc, Color.White);
			gfx.SetToMaterial(null);
			gfx.Draw<Quad>(new Quad(uiScreenRect, _color * colorScale));
			using (gfx.PushClipperIntersect((IntRect)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(uiScreenRect))))
			{
				Font.Default.DrawText(gfx, _text, textLoc, GetTextContrastColor());
			}
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
		}

		/// <summary>
		/// Returns the text color that contrasts well with the sample color.
		/// </summary>
		private Color GetTextContrastColor()
		{
			float max = Mathx.Max(_color.R, Mathx.Max(_color.G, _color.B));
			if (!(max > 0.5f))
			{
				return Color.White;
			}
			return Color.Black;
		}

		/// <summary>
		/// Declares a new SampleWidget.
		/// </summary>
		public static bool Declare(IQuickGui gui, bool? expanded, string text, Color color, float percentStartTime, float percentDuration)
		{
			switch (gui.Phase)
			{
			case QuickGuiPhase.Declaration:
			{
				SampleWidget sw2 = gui.DeclareWidget(QuickType.Instance);
				if (!expanded.HasValue)
				{
					sw2._expandButton.Text = "";
					sw2._expandButton.SelfInputActive = false;
				}
				else
				{
					sw2._expandButton.Text = (expanded.Value ? "-" : "+");
					sw2._expandButton.SelfInputActive = true;
				}
				sw2._text = text;
				sw2._color = color;
				sw2._percentStartTime = percentStartTime;
				sw2._percentDuration = percentDuration;
				return false;
			}
			case QuickGuiPhase.Output:
			{
				if (gui.TryRetrieveWidget(QuickType.Instance, out var sw))
				{
					if (sw._expandButton.WasClicked)
					{
						gui.InvalidateFutureRetrievals();
						sw._expandButton.WasClicked = false;
						return true;
					}
					return false;
				}
				return false;
			}
			default:
				throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
			}
		}
	}

	/// <summary>
	/// A single node in the sample tree.
	/// </summary>
	private class SampleNode
	{
		private readonly struct QueuedSample(DateTime timeEnqueued, TimeSpan startTime, TimeSpan duration, TimeSpan frameDuration)
		{
			public readonly DateTime TimeEnqueued = timeEnqueued;

			public readonly TimeSpan StartTime = startTime;

			public readonly TimeSpan Duration = duration;

			public readonly TimeSpan FrameDuration = frameDuration;
		}

		private readonly Queue<QueuedSample> _queuedSamples = new Queue<QueuedSample>();

		private TimeSpan _totalStartTime;

		private TimeSpan _totalDuration;

		private TimeSpan _totalFrameDuration;

		private DateTime _lastGoodUpdateTime;

		private List<SampleNode>? _subNodes;

		private int _markNum;

		/// <summary>
		/// Gets the name of this sample.
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// Gets the colored bar sprite for this sample.
		/// </summary>
		public Sprite Sprite { get; } = new Sprite((Texture?)null, Color.White, Vector2.Zero, Rect.Zero);

		/// <summary>
		/// Gets the start time of this sample as a rolling average 0-100 percentage of the frame duration.
		/// </summary>
		public float PercentStartTime => (float)(_totalStartTime.TotalSeconds / _totalFrameDuration.TotalSeconds * 100.0);

		/// <summary>
		/// Gets the duration of this sample as a rolling average 0-100 percentage of the frame duration.
		/// </summary>
		public float PercentDuration => (float)(_totalDuration.TotalSeconds / _totalFrameDuration.TotalSeconds * 100.0);

		/// <summary>
		/// Gets the number of sub-nodes inside this SampleNode.
		/// </summary>
		public int SubNodeCount => _subNodes?.Count ?? 0;

		/// <summary>
		/// Gets the sub-node at the specified index.
		/// </summary>
		public SampleNode this[int index] => _subNodes[index];

		/// <summary>
		/// Gets or sets whether this node is expanded in the GUI.
		/// </summary>
		public bool IsExpanded { get; set; }

		/// <summary>
		/// Creates a new SampleNode initialized with the specified name.
		/// </summary>
		public SampleNode(string name)
		{
			Name = name;
		}

		/// <summary>
		/// Updates the contents of this SampleNode and its subtree with the specified samples.
		/// </summary>
		public void Update(Queue<Sample?>? samples, int markNum, TimeSpan frameDuration, DateTime now, DateTime expireTime)
		{
			Sample ourSample = samples?.Dequeue();
			UpdateWithSample(ourSample, markNum, frameDuration, now, expireTime);
			Sample subSample;
			while (samples != null && samples.Count > 0 && (subSample = samples.Peek()).ParentSample == ourSample)
			{
				SampleNode subNode = FindUnusedSubNode(subSample.Name, markNum);
				if (subNode == null)
				{
					subNode = new SampleNode(subSample.Name);
					(_subNodes ?? (_subNodes = new List<SampleNode>())).Add(subNode);
				}
				subNode.Update(samples, markNum, frameDuration, now, expireTime);
			}
			if (_subNodes == null)
			{
				return;
			}
			_subNodes.RemoveAll((SampleNode sampleNode) => sampleNode._lastGoodUpdateTime < expireTime);
			for (int i = 0; i < _subNodes.Count; i++)
			{
				SampleNode subNode2 = _subNodes[i];
				if (subNode2._markNum != markNum)
				{
					subNode2.Update(null, markNum, frameDuration, now, expireTime);
				}
			}
			_subNodes.Sort((SampleNode sn1, SampleNode sn2) => sn1.PercentStartTime.CompareTo(sn2.PercentStartTime));
		}

		/// <summary>
		/// Updates the current state of this node with the specified sample information.
		/// </summary>
		private void UpdateWithSample(Sample? sample, int markNum, TimeSpan frameDuration, DateTime now, DateTime expireTime)
		{
			if (sample != null)
			{
				Sprite.VertexColor = sample.Color;
				_lastGoodUpdateTime = now;
			}
			_markNum = markNum;
			TimeSpan startTime = sample?.StartTime ?? ((_queuedSamples.Count > 0) ? new TimeSpan((long)(_totalStartTime.TotalSeconds / _totalFrameDuration.TotalSeconds * (double)frameDuration.Ticks)) : TimeSpan.Zero);
			TimeSpan duration = ((sample != null) ? (sample.EndTime - sample.StartTime) : TimeSpan.Zero);
			_totalStartTime += startTime;
			_totalDuration += duration;
			_totalFrameDuration += frameDuration;
			_queuedSamples.Enqueue(new QueuedSample(now, startTime, duration, frameDuration));
			while (_queuedSamples.Count > 0 && _queuedSamples.Peek().TimeEnqueued < expireTime)
			{
				QueuedSample qs = _queuedSamples.Dequeue();
				_totalStartTime -= qs.StartTime;
				_totalDuration -= qs.Duration;
				_totalFrameDuration -= qs.FrameDuration;
			}
		}

		/// <summary>
		/// Finds a sub-node matching the specified name that has not yet been marked, or null if there is no such node.
		/// </summary>
		private SampleNode? FindUnusedSubNode(string name, int markNum)
		{
			if (_subNodes == null)
			{
				return null;
			}
			for (int i = 0; i < _subNodes.Count; i++)
			{
				SampleNode subNode = _subNodes[i];
				if (subNode.Name == name && subNode._markNum != markNum)
				{
					return subNode;
				}
			}
			return null;
		}
	}

	private readonly Queue<Sample?> _samples = new Queue<Sample>();

	private readonly SampleNode _treeRoot = new SampleNode("ROOT");

	private int _nextMarkNum = int.MinValue;

	private bool _paused;

	private float _rollingAvg = 1f;

	/// <summary>
	/// Creates the ProfilerWindow.
	/// </summary>
	public ProfilerWindow()
		: base(null)
	{
		Size = new Vector2(400f, 300f);
		TitleText = "Profiler";
		NineSlice.CenterSprite.VertexColor = new Color(0f, 0f, 0f, 0.8f);
		Children.BorderPadding = new Borders(2f);
		Children.WidgetPadding = new Vector2(0f, 0f);
		QuickWidgetManager.Callback = OnProfilerGui;
		QuickWidgetManager menuQwm = new QuickWidgetManager(OnOptionsGui, TitleBox);
		TitleBox.Components.Add(menuQwm);
	}

	/// <summary>
	/// Called to generate the dropdown options menu.
	/// </summary>
	private void OnOptionsGui(QuickGui gui)
	{
		bool open;
		using (gui.MenuCategory("Options", out open, QuickWidgetModifiers.Dock(DockMode.Right)))
		{
			if (open)
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(250f), QuickWidgetModifiers.MaxAutoWidth(250f)))
				{
					gui.Label(" Rolling Average: ", QuickWidgetModifiers.PercentileWidth(60f), QuickWidgetModifiers.TextAlignLeft);
					gui.SingleEditField(ref _rollingAvg, QuickWidgetModifiers.PercentileWidth(40f), QuickWidgetModifiers.ToolTip("seconds"));
				}
				gui.MenuToggleItem(ToggleButton.Style.Check, "Paused", ref _paused);
			}
		}
	}

	/// <summary>
	/// Called to generate the profiler GUI.
	/// </summary>
	private void OnProfilerGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		if (!_paused && ((IQuickGui)gui).Phase == QuickGuiPhase.Declaration)
		{
			_samples.Enqueue(null);
			Profiler.GetLastFrameProfilingInfo(_samples, out var totalFrameTime);
			_treeRoot.Update(_samples, _nextMarkNum++, totalFrameTime, DateTime.Now, DateTime.Now - TimeSpan.FromSeconds(_rollingAvg));
		}
		for (int i = 0; i < _treeRoot.SubNodeCount; i++)
		{
			OnSampleGui(gui, _treeRoot[i], 0, 100f);
		}
	}

	/// <summary>
	/// Generates the profiler samples GUI for the specified sub-tree.
	/// </summary>
	private static void OnSampleGui(QuickGui gui, SampleNode sampleNode, int indent, float parentPercentDuration)
	{
		bool? expanded = ((sampleNode.SubNodeCount > 0) ? new bool?(sampleNode.IsExpanded) : ((bool?)null));
		float percentOfParent = sampleNode.PercentDuration / parentPercentDuration * 100f;
		string text = new string('\t', indent) + ((indent > 0) ? $"{sampleNode.Name}\t{sampleNode.PercentDuration:.0}% ({percentOfParent:.0}%)" : $"{sampleNode.Name}\t{sampleNode.PercentDuration:.0}%");
		if (SampleWidget.Declare(gui, expanded, text, sampleNode.Sprite.VertexColor, sampleNode.PercentStartTime, sampleNode.PercentDuration))
		{
			sampleNode.IsExpanded = !expanded.Value;
		}
		if (sampleNode.IsExpanded)
		{
			for (int i = 0; i < sampleNode.SubNodeCount; i++)
			{
				OnSampleGui(gui, sampleNode[i], indent + 1, sampleNode.PercentDuration);
			}
		}
	}
}
