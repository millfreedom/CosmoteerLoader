using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Developer.Statuses;

internal class StatusOverlayRenderer : BaseOverlayRenderer
{
	public enum StatusValueRenderMode
	{
		None,
		First,
		Max,
		Min,
		Combined
	}

	private static readonly TextRenderer s_textRenderer = new TextRenderer("", IntRect.Zero, PerformanceMode.Dynamic)
	{
		Font = WidgetRules.Instance.ShadowFont,
		Color = WidgetRules.Instance.Label.TextRenderer.Color,
		HAlignment = HAlignment.Center,
		VAlignment = VAlignment.Center,
		OversizeMode = OversizeMode.Wrap,
		FontSize = 12,
		XmlFormatting = true,
		UseOrthographicTransforms = true
	};

	public StatusType? StatusType { get; set; }

	public StatusValueRenderMode StatusValueMode { get; set; } = StatusValueRenderMode.Combined;

	public bool RenderStatusValues { get; set; } = true;

	public bool RenderStatusDurations { get; set; } = true;

	public StatusOverlayRenderer(GameRoot game)
		: base(game)
	{
	}

	protected override void DrawOverlays()
	{
		if (StatusType == null)
		{
			return;
		}
		TempList<Ship> ships = TempList<Ship>.Alloc();
		Sim.Ships.GetOnScreen(ships);
		foreach (Ship ship in ships)
		{
			DrawShipOverlays(ship);
		}
	}

	private void DrawShipOverlays(Ship ship)
	{
		switch (StatusType.Layer)
		{
		case StatusLayer.Tile:
			_DrawTileOverlays();
			break;
		case StatusLayer.Part:
			_DrawPartOverlays();
			break;
		default:
			throw new InvalidEnumArgumentException("Layer");
		}
		void _DrawBounds(IntRect bounds)
		{
			App.Dev.DrawRect(ship.TransformShapeToWorld((RotRect)bounds), Color.Red, ship.Sim);
		}
		void _DrawPartOverlays()
		{
			if (!ship.Statuses.TryGetPartHandler(StatusType, out PartStatusHandler handler))
			{
				return;
			}
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				App.Graphics.SetToMaterial(null);
				foreach (var (part, info) in handler.GetActiveStatusLocations())
				{
					App.Graphics.Draw<Quad>(new Quad(part.Rect, new Color(1f, 1f, 0f, 0.25f)));
					_RenderStatusText(info, part.Rect);
				}
				_DrawBounds(handler.Bounds);
			}
		}
		void _DrawTileOverlays()
		{
			if (!ship.Statuses.TryGetTileHandler(StatusType, out TileStatusHandler handler))
			{
				return;
			}
			using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
			{
				foreach (var activeStatusLocation in handler.GetActiveStatusLocations())
				{
					var (location, info) = activeStatusLocation;
					App.Graphics.SetToMaterial(null);
					App.Graphics.Draw<Quad>(new Quad(new Rect((Vector2)location, new Vector2(1f, 1f)), new Color(1f, 1f, 0f, 0.25f)));
					_RenderStatusText(info, new Rect((Vector2)location, in Vector2.One));
				}
				_DrawBounds(handler.Bounds);
			}
		}
		void _RenderStatusText(IStatusLocationInfo info, Rect shipRect)
		{
			IntRect textRect = (IntRect)ILSpyHelper_AsRefReadOnly(Game.Sim.Viewport.TransformScreenShapeFromWorld(ship.TransformShapeToWorld(shipRect)));
			if (textRect.Width >= 30 || textRect.Height >= 30)
			{
				textRect.Inflate(-5, 0);
				float? value = null;
				switch (StatusValueMode)
				{
				case StatusValueRenderMode.First:
					value = info.First().Value;
					break;
				case StatusValueRenderMode.Max:
					value = info.MaxBy((IStatus s) => s.Value).Value;
					break;
				case StatusValueRenderMode.Min:
					value = info.MinBy((IStatus s) => s.Value).Value;
					break;
				case StatusValueRenderMode.Combined:
					value = info.CombinedValue;
					break;
				default:
					throw new InvalidEnumArgumentException("StatusValueMode");
				case StatusValueRenderMode.None:
					break;
				}
				StringBuilder sb = new StringBuilder();
				if (value.HasValue)
				{
					sb.Append(value.GetValueOrDefault().ToString("F2"));
				}
				if (RenderStatusDurations && _TryGetMinDuration(info, out var duration))
				{
					sb.Append((sb.Length == 0) ? $"{duration:F2}s" : $"\n{duration:F2}s");
				}
				s_textRenderer.Text = sb.ToString();
				s_textRenderer.Rect = textRect;
				s_textRenderer.BackgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.75f);
				s_textRenderer.Draw();
			}
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
		}
		bool _TryGetMinDuration(IStatusLocationInfo info, out float duration)
		{
			duration = 0f;
			IEnumerable<IStatus> withDuration = info.Where((IStatus s) => s.Duration >= 0f);
			IStatus min = withDuration.MinBy((IStatus s) => s.GetRemainingDuration(Sim.LogicalTime));
			if (min == null)
			{
				return false;
			}
			duration = min.GetRemainingDuration(Sim.LogicalTime);
			return true;
		}
	}
}
