using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// A large circular area that can be captured by a player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class BuildBattleCapturePoint : SceneComponent
{
	[Serialize]
	private int _team;

	[Serialize]
	private Interpolated<float> _captureProgress;

	[Serialize]
	private bool _isCaptured;

	[Serialize]
	private int? _occupyingTeam;

	private Time _fullCaptureTime;

	private Time _teamChangeTime;

	private int _prevCapturedTeam = -1;

	private float? _clockScale;

	private readonly TextRenderer _tr;

	/// <summary>
	/// Gets the rules for this CapturePoint.
	/// </summary>
	public CapturePointRules Rules { get; }

	/// <summary>
	/// Gets the rules for BuildBattle mode.
	/// </summary>
	public BuildBattleModeRules ModeRules => GameApp.Rules.BuildBattleMode;

	/// <summary>
	/// Gets the GameRoot that contains this CapturePoint.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Gets the SimRoot that contains this CapturePoint.
	/// </summary>
	public SimRoot? Sim => RootNode as SimRoot;

	/// <summary>
	/// Gets the game mode manager.
	/// </summary>
	public BuildBattleGameModeManager GameMode => (BuildBattleGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the sim mode manager.
	/// </summary>
	public BuildBattleSimModeManager SimMode => (BuildBattleSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the world-relative location of this CapturePoint.
	/// </summary>
	public Vector2 Location { get; }

	/// <summary>
	/// Gets the world-relative circle that defines the location of this CapturePoint.
	/// </summary>
	public Circle Circle => new Circle(Location, Rules.Radius);

	/// <summary>
	/// Gets the team that owns this capture point, or -1 if it is not owned by any team.
	/// </summary>
	public int Team
	{
		get
		{
			if (!_isCaptured)
			{
				return -1;
			}
			return _team;
		}
	}

	/// <summary>
	/// Gets whether this capture point is currently being contested by a team that is not its owner.
	/// </summary>
	public bool IsContested
	{
		get
		{
			if (_occupyingTeam.HasValue)
			{
				if (_team >= 0)
				{
					return _occupyingTeam != _team;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the amount of income provided by this capture point.
	/// </summary>
	public int Income { get; }

	/// <summary>
	/// Creates a new CapturePoint.
	/// </summary>
	public BuildBattleCapturePoint(CapturePointRules rules, Vector2 location, int startingTeam, BuildBattleInit init, int nameIndex)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		Location = location;
		Income = (int)((float)init.CapturePointIncome * rules.IncomeRate);
		FixedUpdateBucket = 19;
		RenderBucket = -1030;
		RenderLayer = 4;
		_team = startingTeam;
		_isCaptured = startingTeam >= 0;
		_captureProgress.Set(_isCaptured ? 1 : 0);
		_tr = new TextRenderer("", IntRect.Zero, PerformanceMode.Static);
		_tr.Font = WidgetRules.Instance.ShadowFont;
		_tr.HAlignment = HAlignment.Center;
		_tr.VAlignment = VAlignment.Top;
		_tr.XmlFormatting = true;
		_tr.Clip = false;
		_tr.UseOrthographicTransforms = false;
	}

	/// <summary>
	/// Calculates the integrity hash for this capture point.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_team.GetIntegrityHash(iHash);
		_isCaptured.GetIntegrityHash(iHash);
		_captureProgress.Current.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Renders this capture point onto the minimap.
	/// </summary>
	public void DrawForMinimap(float pixelScale)
	{
		DrawPoint(Rules.MinimapThicknessScale * pixelScale);
	}

	/// <summary>
	/// Resets this capture point back to its completely not-captured state.
	/// </summary>
	public void Reset()
	{
		_team = -1;
		_isCaptured = false;
		_captureProgress.Set(0f);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_occupyingTeam = GetOccupyingTeam();
		int localPlayerTeam = Game.LocalPlayerState.Team;
		float oldCaptureProgress = _captureProgress;
		float newCaptureProgress = _captureProgress;
		bool flag;
		if (_isCaptured)
		{
			if (_occupyingTeam != _team)
			{
				int? occupyingTeam = _occupyingTeam;
				if (occupyingTeam.HasValue)
				{
					int valueOrDefault = occupyingTeam.GetValueOrDefault();
					if (valueOrDefault < 0 && valueOrDefault != -2)
					{
						flag = false;
						goto IL_00d4;
					}
				}
				flag = true;
				goto IL_00d4;
			}
			newCaptureProgress += fixedUpdater.Interval / Rules.TimeToUncapture;
			if (oldCaptureProgress < 1f && newCaptureProgress >= 1f)
			{
				_fullCaptureTime = App.Clock.Time;
			}
		}
		else if (_team >= 0)
		{
			if (_team == _occupyingTeam)
			{
				newCaptureProgress += fixedUpdater.Interval / Rules.TimeToCapture;
				if (newCaptureProgress >= 1f)
				{
					_isCaptured = true;
					_prevCapturedTeam = -1;
					_teamChangeTime = App.Clock.Time;
					_fullCaptureTime = App.Clock.Time;
					if (_team == localPlayerTeam)
					{
						App.Audio.Play(Rules.ActivateSound, AudioGroups.Interface);
					}
				}
			}
			else
			{
				newCaptureProgress -= fixedUpdater.Interval / Rules.TimeToCapture;
				if (newCaptureProgress <= 0f)
				{
					_team = -1;
				}
			}
		}
		else if (_occupyingTeam >= 0)
		{
			newCaptureProgress += fixedUpdater.Interval / Rules.TimeToCapture;
			_team = _occupyingTeam.Value;
		}
		goto IL_02b9;
		IL_00d4:
		if (flag)
		{
			newCaptureProgress -= fixedUpdater.Interval / Rules.TimeToUncapture;
			if (newCaptureProgress <= 0f)
			{
				_isCaptured = false;
				_prevCapturedTeam = _team;
				_team = -1;
				_teamChangeTime = App.Clock.Time;
				if (_prevCapturedTeam == localPlayerTeam)
				{
					App.Audio.Play(Rules.DeactivateSound, AudioGroups.Interface);
				}
			}
			else if (oldCaptureProgress >= 1f)
			{
				_fullCaptureTime = App.Clock.Time;
				if (_team == localPlayerTeam)
				{
					App.Audio.Play(Rules.AlertSound, AudioGroups.Interface);
				}
			}
		}
		goto IL_02b9;
		IL_02b9:
		_captureProgress.Update(Mathx.Clamp01(newCaptureProgress));
	}

	/// <summary>
	/// Returns the sole team that is currently occupying this capture point.
	/// Returns -1 if there are multiple teams contesting it and the owning team is one of them.
	/// Returns -2 if there are multiple teams contesting it and the owning team is NOT one of them.
	/// Returns null if there are no teams in it.
	/// </summary>
	private int? GetOccupyingTeam()
	{
		int? occupyingTeam = null;
		bool includesOwningTeam = false;
		int? num;
		using (TempList<Ship> ships = TempList<Ship>.Alloc())
		{
			Sim.Ships.DetFindIntersectingWith(Circle, ships, approximate: false, false, (Ship s) => s.Metadata.Team >= 0 && s.IsSignificant && s.Commands.CanExecuteCommands);
			foreach (Ship ship in ships)
			{
				int shipTeam = ship.Metadata.Team;
				if (occupyingTeam.HasValue)
				{
					int ot = occupyingTeam.GetValueOrDefault();
					if (ot != shipTeam)
					{
						occupyingTeam = -1;
					}
				}
				else
				{
					occupyingTeam = shipTeam;
				}
				if (_isCaptured && _team == shipTeam)
				{
					includesOwningTeam = true;
				}
			}
			num = occupyingTeam;
			num = ((!(num < 0)) ? occupyingTeam : new int?(includesOwningTeam ? (-1) : (-2)));
		}
		return num;
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		DrawPoint(camera.Node.WorldUniformScale);
		DrawText();
	}

	/// <summary>
	/// Draws this capture point.
	/// </summary>
	private void DrawPoint(float thicknessScale)
	{
		float captureProgress = _captureProgress.Lerp(Sim.FixedUpdater.TValue);
		if (captureProgress > 0f)
		{
			CircleRenderer cr = Rules.ProgressCircle;
			float radius = Rules.Radius * captureProgress;
			float innerT = Mathx.InverseLerp(_fullCaptureTime, _fullCaptureTime + Rules.ProgressCircleTransitionDuration, App.Clock.Time);
			cr.InnerRadius = radius * (((float)_captureProgress >= 1f) ? innerT : (1f - innerT));
			float oldThickness = cr.Thickness;
			cr.Thickness = radius - cr.InnerRadius;
			cr.Draw(App.Graphics, Location, GameMode.GetTeamUIColor(_team));
			cr.Thickness = oldThickness;
		}
		Color prevColor = GameMode.GetTeamUIColor(_prevCapturedTeam);
		Color curColor = GameMode.GetTeamUIColor(Team);
		float colorT = Mathx.InverseLerp(_teamChangeTime, _teamChangeTime + Rules.ColorTransitionDuration, App.Clock.Time);
		Color color = Color.Lerp(in prevColor, in curColor, colorT);
		color *= Color.Lerp(in Color.White, in Rules.TransitionColorMultiply, Mathx.Wave(colorT, 1f));
		Rules.Circle.Draw(Circle.Center, Circle.Radius + Rules.Circle.Thickness * thicknessScale / 2f, thicknessScale, color);
	}

	/// <summary>
	/// Draws the text under this capture point.
	/// </summary>
	private void DrawText()
	{
		if (!_clockScale.Equals(Sim.ClockScale.Confirmed))
		{
			int nameIndex = GetNameIndex();
			if (!Strings.TryGetText($"DominationMode/CapturePointNames/{nameIndex}", out string name))
			{
				name = (nameIndex + 1).ToString();
			}
			_tr.Text = Strings.FormatText("BuildBattleMode/CapturePointFmt", name, Income, ModeRules.CapturePointIncomeInterval / Sim.ClockScale.Confirmed);
		}
		float alpha = Mathx.InverseLerp(Rules.TextFadeZoomRange, Sim.Camera.UniformScale);
		float yOffset = Rules.Radius + Rules.TextYOffset * Sim.Camera.UniformScale;
		Vector2 screenPoint = Sim.Viewport.TransformScreenPointFromWorld(Location + new Vector2(0f, yOffset));
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics) * Matrix.Translation(in screenPoint)))
		{
			_tr.FontScale = GuiRoot.GlobalUIScale;
			_tr.Draw(new Color(1f, 1f, 1f, alpha));
		}
	}

	/// <summary>
	/// Returns the world-relative bounding rect containing the renderable portions of this component.
	/// Returns null if this component should not be rendered.
	/// </summary>
	protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		return Circle.BoundingRect;
	}

	/// <summary>
	/// Returns the name index of this capture point.
	/// </summary>
	private int GetNameIndex()
	{
		for (int i = 0; i < SimMode.CapturePoints.Count; i++)
		{
			if (SimMode.CapturePoints[i] == this)
			{
				return i;
			}
		}
		throw new Exception("Internal error.");
	}
}
