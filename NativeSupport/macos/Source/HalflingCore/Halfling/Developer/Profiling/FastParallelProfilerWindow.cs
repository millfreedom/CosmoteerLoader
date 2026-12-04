using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Performance;
using Halfling.Pooling;

namespace Halfling.Developer.Profiling;

/// <summary>
/// Displays real-time profiling results for FastParallel.
/// </summary>
internal class FastParallelProfilerWindow : WindowBox
{
	private readonly Widget _renderWidget;

	/// <summary>
	/// Creates a new FastParallelProfilerWindow.
	/// </summary>
	public FastParallelProfilerWindow()
	{
		Size = new Vector2(400f, 300f);
		TitleText = "FastParallel Profiler";
		ToggleButton pause = new ToggleButton(ToggleButton.Style.Check);
		pause.Text = "PAUSE";
		pause.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		pause.DockMode = DockMode.Right;
		pause.Selected += delegate
		{
			FastParallel.EnableProfiling = false;
		};
		pause.Deselected += delegate
		{
			FastParallel.EnableProfiling = true;
		};
		TitleBox.DockedChildren.Add(pause);
		_renderWidget = new Widget();
		_renderWidget.Height = 100f;
		_renderWidget.PercentileWidth = 100f;
		_renderWidget.Components.Add(new WidgetDelegatedRenderer(OnRender, _renderWidget));
		AddChild(_renderWidget);
		Button zoomIn = new Button();
		zoomIn.Text = "+";
		zoomIn.Width = 32f;
		zoomIn.DockMode = DockMode.Right;
		zoomIn.Clicked += delegate
		{
			_renderWidget.PercentileWidth = _renderWidget.AnchorRect.Width * 200f;
		};
		TitleBox.DockedChildren.Add(zoomIn);
		Button zoomOut = new Button();
		zoomOut.Text = "-";
		zoomOut.Width = 32f;
		zoomOut.DockMode = DockMode.Right;
		zoomOut.Clicked += delegate
		{
			_renderWidget.PercentileWidth = _renderWidget.AnchorRect.Width * 50f;
		};
		TitleBox.DockedChildren.Add(zoomOut);
		Activated += OnActivated;
		Deactivated += OnDeactivated;
	}

	/// <summary>
	/// Called when this FastParallelProfilerWindow is activated.
	/// </summary>
	private static void OnActivated(object? sender, EventArgs e)
	{
		FastParallel.EnableProfiling = true;
	}

	/// <summary>
	/// Called when this FastParallelProfilerWindow is deactivated.
	/// </summary>
	private static void OnDeactivated(object? sender, EventArgs e)
	{
		FastParallel.EnableProfiling = false;
	}

	/// <summary>
	/// Renders the profiler info.
	/// </summary>
	private void OnRender(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		double totalNS;
		using (gfx.PushClipperIntersect(pixelRect))
		{
			FastParallel.GetProfilerResults(out TimeSpan totalTime, out IReadOnlyList<FastParallel.ProfilerTask> tasks, out int threadCount);
			totalNS = totalTime.TotalNanoseconds;
			foreach (FastParallel.ProfilerTask task in tasks)
			{
				Color c1 = new Color(1f, 0f, 0f, 0.2f);
				Color c2 = new Color(1f, 1f, 1f, 0.2f);
				string text = $"{task.Name}\n{task.JobCount} jobs (batch size: {task.BatchSize})";
				_DrawTimeRect(task.Start, task.Overhead1End, uiScreenRect.Top, uiScreenRect.Bottom, c1, text);
				_DrawTimeRect(task.Overhead1End, task.Overhead2Start, uiScreenRect.Top, uiScreenRect.Bottom, c2);
				_DrawTimeRect(task.Overhead2Start, task.End, uiScreenRect.Top, uiScreenRect.Bottom, c1);
			}
			using TempFastRand rand = TempFastRand.Alloc(0uL);
			float rowTop = uiScreenRect.Top + 40f;
			float rowBottom = rowTop + 32f;
			for (int i = 0; i < threadCount; i++)
			{
				string text2 = ((i == 0) ? "Main Thread" : $"Helper #{i}");
				Font.Default.DrawText(App.Graphics, text2, new Vector2(uiScreenRect.Left, rowTop), Color.White, default, 12);
				FastParallel.GetProfilerThreadInfo(i, out FastParallel.ProfilerThreadInterval wakeTime, out IReadOnlyList<FastParallel.ProfilerThreadInterval> jobs);
				_DrawTimeRect(wakeTime.Start, wakeTime.End, rowTop, rowTop + 1f, Color.White);
				for (int j = 0; j < jobs.Count; j++)
				{
					FastParallel.ProfilerThreadInterval job = jobs[j];
					Color c3 = rand.Color(1f);
					_DrawTimeRect(job.Start, job.End, rowTop, rowBottom, c3);
				}
				rowTop += 32f;
				rowBottom += 32f;
			}
			float height = rowBottom - uiScreenRect.Top - 32f;
			if (Mathx.Abs(height - _renderWidget.Height) > 1f)
			{
				_renderWidget.Height = height;
			}
		}
		void _DrawTimeRect(TimeSpan startTime, TimeSpan endTime, float top, float bottom, Color color, string? text3 = null)
		{
			float startT = (float)Mathx.InverseLerp(0.0, totalNS, startTime.TotalNanoseconds);
			float endT = (float)Mathx.InverseLerp(0.0, totalNS, endTime.TotalNanoseconds);
			float left = Mathx.Lerp(uiScreenRect.Left, uiScreenRect.Right, startT);
			float right = Mathx.Lerp(uiScreenRect.Left, uiScreenRect.Right, endT);
			Rect r = Rect.FromEdges(left, top, right, bottom);
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Quad>(new Quad(r, color));
			if (text3 != null)
			{
				Font.Default.DrawText(App.Graphics, text3, r.TopLeftCorner, Color.White, default, 12);
			}
		}
	}
}
