using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// Allows the player to target crew squads.
/// </summary>
internal class TargetSquadsState : BaseCrewState
{
	/// <summary>
	/// Stores information needed to render the overlay for the specified part.
	/// </summary>
	private struct PartOverlayInfo
	{
		public bool Highlight;

		public PartType Type;

		public bool IsSource;

		public int OverridePriority;

		public OverlayState OverlayState;
	}

	/// <summary>
	/// Identifies the type of part whose overlay is being rendered.
	/// </summary>
	private enum PartType
	{
		Source,
		Target
	}

	/// <summary>
	/// Specifies how a resource type overlay should be rendered.
	/// </summary>
	private enum OverlayState
	{
		Dim,
		Pulsing,
		Selected
	}

	/// <summary>
	/// Specifies how a target line overlay should be rendered.
	/// </summary>
	private enum TargetLineState
	{
		Dim,
		Full,
		Selected
	}

	private readonly CrewToolbox _toolbox;

	private readonly Dictionary<Part, Wrapper<float>> _highlightOpacities = new Dictionary<Part, Wrapper<float>>();

	private readonly HashSet<CrewSource> _selectedSources = new HashSet<CrewSource>();

	private Part? _justRemovedTarget;

	private readonly ImageButton _clearTargetsBtn;

	protected RotRect? _frSelectionRect;

	private bool _canSelect = true;

	/// <summary>
	/// Creates a new TargetSquadsState.
	/// </summary>
	public TargetSquadsState(GameRoot game, CrewToolbox toolbox)
		: base(game)
	{
		if (toolbox == null)
		{
			throw new ArgumentNullException("toolbox");
		}
		_toolbox = toolbox;
		_clearTargetsBtn = new ImageButton(Rules.ClearSquadTargetsIcon);
		_clearTargetsBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_clearTargetsBtn.Size = new Vector2(50f, 50f);
		_clearTargetsBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/ClearTargetsTip");
		_clearTargetsBtn.Clicked += OnClearTargetsClicked;
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		CullSelectedSource(ship);
		Game.Cursor = ((_selectedSources.Count > 0 && !Inputs.Game.Selection && !Inputs.Game.AppendSelection) ? Rules.TargetToolSelectionCursor : Rules.TargetToolCursor);
		if (!_canSelect)
		{
			_canSelect = !Inputs.Game.Selection;
		}
		if (_frSelectionRect.HasValue && (bool)Inputs.Game.Selection && !Inputs.Game.Selection.WasPressed)
		{
			RotRect r = _frSelectionRect.Value;
			r.Rotation = Sim.Camera.ViewController.FRRotation;
			Vector2 rotatedMouseLoc = Sim.Camera.ViewController.FRMouseLoc.RotateAround(r.Location, 0f - (float)r.Rotation);
			r.Right = rotatedMouseLoc.X;
			r.Bottom = rotatedMouseLoc.Y;
			_frSelectionRect = r;
		}
		else
		{
			if (Inputs.Game.Selection.WasReleased && _frSelectionRect.HasValue)
			{
				OnSelectionFinished(ship);
			}
			if (!Game.Gui.Reacted && _canSelect)
			{
				_frSelectionRect = new RotRect(Sim.Camera.ViewController.FRMouseLoc, in Vector2.Zero, Sim.Camera.ViewController.FRRotation);
			}
			else
			{
				_frSelectionRect = null;
			}
		}
		if ((bool)Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection || _selectedSources.Count <= 0 || !Inputs.Game.Command.WasPressed)
		{
			return;
		}
		Part target = GetTargetPartUnderCursor(ship);
		if (target == null)
		{
			return;
		}
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(ship);
		if (_selectedSources.All((CrewSource s) => s.IsTargetingPart(target)))
		{
			foreach (CrewSource source in _selectedSources)
			{
				rui.RemoveTarget(source, target);
				foreach (var (mirroredSource, mirroredTarget) in GetMirroredSourceTargetPairs(source, target))
				{
					rui.RemoveTarget(mirroredSource, mirroredTarget);
				}
			}
			_justRemovedTarget = target;
			App.Audio.Play(Rules.RemoveSquadTargetSound, AudioGroups.Interface);
		}
		else
		{
			foreach (CrewSource source2 in _selectedSources)
			{
				rui.AddTarget(source2, target);
				foreach (var (mirroredSource2, mirroredTarget2) in GetMirroredSourceTargetPairs(source2, target))
				{
					rui.AddTarget(mirroredSource2, mirroredTarget2);
				}
			}
			App.Audio.Play(Rules.AddSquadTargetSound, AudioGroups.Interface);
		}
		ship.RoleHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
		ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		CullSelectedSource(ship);
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			using TempHashSet<CrewSource> selectableSources = TempHashSet<CrewSource>.Alloc();
			GetSourcesToSelect(ship, selectableSources);
			using TempDictionary<Part, PartOverlayInfo> parts = TempDictionary<Part, PartOverlayInfo>.Alloc();
			using TempDictionary<(Part, Part), TargetLineState> targetLines = TempDictionary<(Part, Part), TargetLineState>.Alloc();
			GetOverlayInfo(ship, selectableSources, parts, targetLines);
			DrawRectHighlightOverlays(parts);
			foreach (CrewSource source in _selectedSources)
			{
				Rules.SelectedPartNineSlice.Draw(source.Part.Rect, Color.White);
				foreach (CrewSource mirrored in GetMirroredSources(source, excludeSelected: true))
				{
					Rules.SelectedMirroredPartNineSlice.Draw(mirrored.Part.Rect, Color.White);
				}
			}
			Part targetPart = (((bool)Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection) ? null : GetTargetPartUnderCursor(ship));
			if (targetPart != null && _selectedSources.All((CrewSource s) => s.Part != targetPart))
			{
				Rules.TentativeTargetNineSlice.Draw(targetPart.Rect, Color.White);
				foreach (Part mirrored2 in BaseCrewState.GetMirroredParts(targetPart))
				{
					Rules.TentativeTargetNineSlice.Draw(mirrored2.Rect, Color.White);
				}
				if (_justRemovedTarget != targetPart)
				{
					foreach (CrewSource source2 in _selectedSources)
					{
						if (source2.IsTargetingPart(targetPart))
						{
							continue;
						}
						DrawTargetLine(source2.Part, targetPart, Rules.TentativeTargetLine);
						_justRemovedTarget = null;
						foreach (var (mirroredSource, mirroredTarget) in GetMirroredSourceTargetPairs(source2, targetPart))
						{
							if (!mirroredSource.IsTargetingPart(mirroredTarget))
							{
								DrawTargetLine(mirroredSource.Part, mirroredTarget, Rules.TentativeTargetLine);
							}
						}
					}
				}
			}
			else
			{
				foreach (CrewSource source3 in selectableSources)
				{
					if (_selectedSources.Contains(source3))
					{
						continue;
					}
					Rules.TentativePartNineSlice.Draw(source3.Part.Rect, Color.White);
					foreach (CrewSource mirrored3 in GetMirroredSources(source3, excludeSelected: true))
					{
						Rules.TentativeMirroredPartNineSlice.Draw(mirrored3.Part.Rect, Color.White);
					}
				}
				_justRemovedTarget = null;
			}
			if (Settings.ShowUnselectedCrewAssignment)
			{
				DrawTargetLines(targetLines, selected: false);
			}
			DrawCrewIcons(ship, parts, selected: false);
			DrawTargetLines(targetLines, selected: true);
			DrawCrewIcons(ship, parts, selected: true);
			RotRect? frSelectionRect = _frSelectionRect;
			if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f)
			{
				RotRect selectionRect = _frSelectionRect.Value.Regularize();
				ISprite sprite = Rules.CrewSelectionFillSprite;
				App.Graphics.SetToMaterial(sprite);
				Color c = sprite.VertexColor * Settings.GetCurrentPlayerColor();
				App.Graphics.Draw<Quad>(new Quad(selectionRect, c, sprite.UVRect));
				ISprite sprite2 = Rules.CrewSelectionOutlineSprite;
				App.Graphics.SetToMaterial(sprite2);
				Color c2 = sprite2.VertexColor * Settings.GetCurrentPlayerColor();
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge1, c2, sprite2.UVRect.LeftEdge));
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge2, c2, sprite2.UVRect.TopEdge));
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge3, c2, sprite2.UVRect.RightEdge));
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge4, c2, sprite2.UVRect.BottomEdge));
			}
			if (targetPart != null)
			{
				BaseSelectionState.DrawTextUnderCursor(_selectedSources.All((CrewSource s) => s.IsTargetingPart(targetPart)) ? Strings.GetText("CrewBox/RemoveTargetLineTip") : Strings.GetText("CrewBox/AddTargetLineTip"));
			}
		}
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public override void GetContextButtons(List<Widget> btns)
	{
		base.GetContextButtons(btns);
		if (_selectedSources.Count > 0)
		{
			_clearTargetsBtn.SelfInputActive = _HasSupplyTargets();
			_clearTargetsBtn.ImageSprite.Shader = (_clearTargetsBtn.SelfInputActive ? Rules.ClearSquadTargetsIcon.Shader : WidgetRules.Instance.DisabledIconShader);
			btns.Add(_clearTargetsBtn);
		}
		bool _HasSupplyTargets()
		{
			foreach (CrewSource source in _selectedSources)
			{
				IReadOnlyCollection<Part>? targetedParts = source.TargetedParts;
				if (targetedParts != null && targetedParts.Count > 0)
				{
					return true;
				}
				foreach (CrewSource mirrored in GetMirroredSources(source, excludeSelected: true))
				{
					IReadOnlyCollection<Part>? targetedParts2 = mirrored.TargetedParts;
					if (targetedParts2 != null && targetedParts2.Count > 0)
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Will be called when this selection state should be reset.
	/// </summary>
	/// <returns>
	/// True if there was anything to reset.
	/// </returns>
	public override bool TryReset()
	{
		if (_selectedSources.Count > 0)
		{
			_selectedSources.Clear();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_selectedSources.Clear();
		_highlightOpacities.Clear();
	}

	/// <summary>
	/// Called when the player finishes selecting sources.
	/// </summary>
	private void OnSelectionFinished(Ship ship)
	{
		using TempHashSet<CrewSource> sources = TempHashSet<CrewSource>.Alloc();
		GetSourcesToSelect(ship, sources);
		if (sources.Count > 0)
		{
			if (sources.Any((CrewSource s) => !_selectedSources.Contains(s)) || (_selectedSources.Count > 1 && !Inputs.Game.AppendSelection))
			{
				if (!Inputs.Game.AppendSelection)
				{
					_selectedSources.Clear();
				}
				_selectedSources.AddRange(sources);
				App.Audio.Play(Rules.SquadSelectSound, AudioGroups.Interface);
			}
			else if (_selectedSources.RemoveRange(sources) > 0)
			{
				App.Audio.Play(Rules.SquadDeselectSound, AudioGroups.Interface);
			}
		}
		else if (_selectedSources.Count > 0 && !Inputs.Game.AppendSelection)
		{
			_selectedSources.Clear();
		}
	}

	/// <summary>
	/// Removes the selected source if it is no longer valid.
	/// </summary>
	private void CullSelectedSource(Ship ship)
	{
		_selectedSources.RemoveWhere((CrewSource s) => s.Ship != ship);
	}

	/// <summary>
	/// Fills the specified collection with the sources that should be selected.
	/// </summary>
	private void GetSourcesToSelect(Ship ship, HashSet<CrewSource> sources)
	{
		if (!_frSelectionRect.HasValue)
		{
			return;
		}
		RotRect selectionRect = _frSelectionRect.Value.Regularize();
		using TempList<Part> parts = TempList<Part>.Alloc();
		ship.Parts.FindIntersectsWithLocalShape(selectionRect, parts);
		foreach (Part part in parts)
		{
			CrewSource s = CrewSource.GetOnPart(part);
			if (s != null)
			{
				sources.Add(s);
			}
		}
	}

	/// <summary>
	/// Returns the targetable part currently underneath the mouse cursor or null, dependent on the currently selected source.
	/// </summary>
	private Part? GetTargetPartUnderCursor(Ship ship)
	{
		if (_selectedSources.Count == 0)
		{
			return null;
		}
		Part part = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
		if (part != null && part.Rules.CanBeCrewSourceTarget)
		{
			return part;
		}
		return null;
	}

	/// <summary>
	/// Draws an overlay that dims all of the ship except for the specified rects.
	/// </summary>
	private void DrawRectHighlightOverlays(Dictionary<Part, PartOverlayInfo> parts)
	{
		App.Graphics.Clear(null, null, 0);
		Part key;
		foreach (KeyValuePair<Part, PartOverlayInfo> part5 in parts)
		{
			part5.Deconstruct(out key, out var value);
			Part part = key;
			PartOverlayInfo info = value;
			if (info.Highlight)
			{
				if (!_highlightOpacities.TryGetValue(part, out Wrapper<float> a))
				{
					_highlightOpacities.Add(part, a = new Wrapper<float>(1f));
				}
				a.Value = Mathx.Max(a.Value - App.Clock.DeltaTime / Rules.PartHighlightTweenTime, 0f);
			}
		}
		using TempList<Part> toRemove = TempList<Part>.Alloc();
		Wrapper<float> value2;
		foreach (KeyValuePair<Part, Wrapper<float>> highlightOpacity in _highlightOpacities)
		{
			highlightOpacity.Deconstruct(out key, out value2);
			Part part2 = key;
			Wrapper<float> a2 = value2;
			if (!parts.TryGetValue(part2, out var info2) || !info2.Highlight)
			{
				a2.Value = Mathx.Min(a2.Value + App.Clock.DeltaTime / Rules.PartHighlightTweenTime, 1f);
				if (a2.Value >= 1f)
				{
					toRemove.Add(part2);
				}
			}
		}
		foreach (Part part3 in toRemove)
		{
			_highlightOpacities.Remove(part3);
		}
		StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
		App.Graphics.StencilBufferMode = new StencilBufferMode(0, 1, 1, StencilComparison.AlwaysPass, StencilModification.ReplaceWithReference);
		foreach (KeyValuePair<Part, Wrapper<float>> highlightOpacity2 in _highlightOpacities)
		{
			highlightOpacity2.Deconstruct(out key, out value2);
			Part part4 = key;
			Wrapper<float> a3 = value2;
			Game.Gui.Rules.Resources.PartHighlightNineSlice.Draw(part4.Rect, new Color(1f, 1f, 1f, a3.Value));
		}
		App.Graphics.StencilBufferMode = new StencilBufferMode(1, 0, 1, StencilComparison.NotEqual, StencilModification.None);
		App.Graphics.SetToMaterial(null);
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
		{
			App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f), Rules.CrewHighlightDimColor));
		}
		App.Graphics.StencilBufferMode = oldStencil;
	}

	/// <summary>
	/// Draws the target lines from sources to targets.
	/// </summary>
	private void DrawTargetLines(Dictionary<(Part, Part), TargetLineState> targetLines, bool selected)
	{
		foreach (var (tuple2, targetLineState2) in targetLines)
		{
			Part source = tuple2.Item1;
			Part target = tuple2.Item2;
			TargetLineState state = targetLineState2;
			bool isSelected = state == TargetLineState.Selected;
			if (isSelected == selected)
			{
				DrawTargetLine(source, target, state switch
				{
					TargetLineState.Dim => Rules.TargetLineDim, 
					TargetLineState.Full => Rules.TargetLineFull, 
					TargetLineState.Selected => Rules.TargetLineSelected, 
					_ => throw new ArgumentOutOfRangeException(), 
				});
			}
		}
	}

	/// <summary>
	/// Draws a target line from the specified source to the specified target.
	/// </summary>
	private void DrawTargetLine(Part source, Part target, CappedLine line)
	{
		float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
		float offset = (float)App.Clock.Time * scale * Rules.TargetLineUSpeed;
		line.Draw(target.LocalPhysicalCenter, source.LocalPhysicalCenter, Color.White, scale, offset);
	}

	/// <summary>
	/// Draws the crew icons for each part.
	/// </summary>
	private void DrawCrewIcons(Ship ship, Dictionary<Part, PartOverlayInfo> parts, bool selected)
	{
		float rot = Sim.Camera.WorldRotation - (float)ship.WorldRotation;
		App.Graphics.SetToMaterial(Rules.CrewOverlayIconBackgroundSprite);
		Part key;
		PartOverlayInfo value;
		foreach (KeyValuePair<Part, PartOverlayInfo> part3 in parts)
		{
			part3.Deconstruct(out key, out value);
			Part part = key;
			PartOverlayInfo info = value;
			bool isSelected = info.OverlayState == OverlayState.Selected;
			if (isSelected == selected)
			{
				Rect r = Rect.CenteredOn(part.LocalPhysicalCenter, Rules.CrewOverlayIconBackgroundSprite.Size * Mathx.Sqrt(Sim.Camera.WorldUniformScale));
				App.Graphics.Draw<Quad>(new Quad(r, rot, Rules.CrewOverlayIconBackgroundSprite));
			}
		}
		App.Graphics.SetToMaterial(Rules.CrewOverlayIcon);
		foreach (KeyValuePair<Part, PartOverlayInfo> part4 in parts)
		{
			part4.Deconstruct(out key, out value);
			Part part2 = key;
			PartOverlayInfo info2 = value;
			bool isSelected2 = info2.OverlayState == OverlayState.Selected;
			if (isSelected2 == selected)
			{
				Color c = info2.OverlayState switch
				{
					OverlayState.Dim => info2.Type switch
					{
						PartType.Source => Rules.SourceOverlayDimColor, 
						PartType.Target => Rules.TargetOverlayDimColor, 
						_ => throw new ArgumentOutOfRangeException(), 
					}, 
					OverlayState.Pulsing => info2.Type switch
					{
						PartType.Source => Color.LerpHSVA(in Rules.SourceOverlayPulsingColorRange.Min, in Rules.SourceOverlayPulsingColorRange.Max, Mathx.Wave(App.Clock.Time, Rules.SourceOverlayPulseInterval)), 
						PartType.Target => Color.LerpHSVA(in Rules.TargetOverlayPulsingColorRange.Min, in Rules.TargetOverlayPulsingColorRange.Max, Mathx.Wave(App.Clock.Time, Rules.TargetOverlayPulseInterval)), 
						_ => throw new ArgumentOutOfRangeException(), 
					}, 
					OverlayState.Selected => info2.Type switch
					{
						PartType.Source => Rules.SourceOverlaySelectedColor, 
						PartType.Target => Rules.TargetOverlaySelectedColor, 
						_ => throw new ArgumentOutOfRangeException(), 
					}, 
					_ => throw new ArgumentOutOfRangeException(), 
				};
				Rect r2 = Rect.CenteredOn(part2.LocalPhysicalCenter, Rules.CrewOverlayIconBackgroundSprite.Size * Mathx.Sqrt(Sim.Camera.WorldUniformScale));
				Quad quad = new Quad(r2, rot, Rules.CrewOverlayIcon);
				quad.MultiplyColor(c);
				App.Graphics.Draw(in quad);
			}
		}
	}

	/// <summary>
	/// Outputs the information needed to render the overlays.
	/// </summary>
	private void GetOverlayInfo(Ship ship, HashSet<CrewSource> sourcesInRect, Dictionary<Part, PartOverlayInfo> parts, Dictionary<(Part Source, Part Target), TargetLineState> targetLines)
	{
		RotRect shipViewRect = ship.TransformShapeFromWorld(Sim.WorldViewRect);
		TempHashSet<CrewSource> selectedSources = TempHashSet<CrewSource>.Alloc();
		TempHashSet<CrewSource> highlightedSources;
		TempHashSet<CrewSource> sourcesUnderCursor;
		try
		{
			if (_toolbox.HoveredRole == null && _selectedSources.Count > 0 && !Inputs.Game.AppendSelection && !Inputs.Game.Selection)
			{
				foreach (CrewSource source in _selectedSources)
				{
					selectedSources.Add(source);
					selectedSources.AddRange(GetMirroredSources(source, excludeSelected: true));
				}
			}
			highlightedSources = TempHashSet<CrewSource>.Alloc();
			try
			{
				if (selectedSources.Count > 0)
				{
					highlightedSources.AddRange(selectedSources);
				}
				else
				{
					foreach (CrewSource source2 in sourcesInRect)
					{
						highlightedSources.Add(source2);
						highlightedSources.AddRange(GetMirroredSources(source2, excludeSelected: false));
					}
				}
				sourcesUnderCursor = TempHashSet<CrewSource>.Alloc();
				try
				{
					foreach (CrewSource source3 in sourcesInRect)
					{
						sourcesUnderCursor.Add(source3);
						sourcesUnderCursor.AddRange(GetMirroredSources(source3, excludeSelected: false));
					}
					foreach (CrewSource source4 in CrewSource.GetAllOnShip(ship))
					{
						_AddPart(source4.Part, PartType.Source);
						_AddTargetLines(source4);
					}
					foreach (Part part in ship.Parts)
					{
						if (part.Rules.CanBeCrewSourceTarget)
						{
							_AddPart(part, PartType.Target);
						}
					}
					if (_toolbox.HoveredRole != null)
					{
						_SelectUpstreamTargets(_toolbox.HoveredRole);
					}
				}
				finally
				{
					if (sourcesUnderCursor != null)
					{
						((IDisposable)sourcesUnderCursor).Dispose();
					}
				}
			}
			finally
			{
				if (highlightedSources != null)
				{
					((IDisposable)highlightedSources).Dispose();
				}
			}
		}
		finally
		{
			if (selectedSources != null)
			{
				((IDisposable)selectedSources).Dispose();
			}
		}
		void _AddPart(Part part2, PartType type)
		{
			if (shipViewRect.IntersectsWith((Rect)part2.Rect))
			{
				CrewSource partSource = CrewSource.GetOnPart(part2);
				bool isHighlightedTarget = highlightedSources.Count > 0 && (partSource == null || !highlightedSources.Contains(partSource)) && highlightedSources.Any((CrewSource hs) => hs.IsTargetingPart(part2));
				if ((selectedSources.Count == 0 && !isHighlightedTarget) || (partSource != null && selectedSources.Contains(partSource)))
				{
					int overridePriority = _GetOverridePriority(type, isValidTarget: false);
					if (!parts.TryGetValue(part2, out var existing) || overridePriority > existing.OverridePriority)
					{
						PartOverlayInfo info = default;
						info.Highlight = type == PartType.Source;
						info.Type = type;
						info.IsSource = existing.IsSource || type == PartType.Source;
						info.OverridePriority = overridePriority;
						if (_toolbox.HoveredRole != null && partSource != null && partSource.Role == _toolbox.HoveredRole)
						{
							info.OverlayState = OverlayState.Selected;
						}
						else if (partSource != null && (selectedSources.Contains(partSource) || sourcesUnderCursor.Contains(partSource)))
						{
							info.OverlayState = OverlayState.Selected;
						}
						else if (type == PartType.Source)
						{
							info.OverlayState = OverlayState.Pulsing;
						}
						else
						{
							info.OverlayState = OverlayState.Dim;
						}
						parts[part2] = info;
					}
				}
				else
				{
					bool isValidTarget = type == PartType.Target;
					int overridePriority2 = _GetOverridePriority(type, isValidTarget);
					if (!parts.TryGetValue(part2, out var existing2) || overridePriority2 > existing2.OverridePriority)
					{
						PartOverlayInfo info2 = default;
						info2.IsSource = existing2.IsSource || type == PartType.Source;
						info2.Highlight = ((_selectedSources.Count > 0) ? ((type == PartType.Target) & isValidTarget) : info2.IsSource);
						info2.Type = type;
						info2.OverridePriority = overridePriority2;
						if ((type == PartType.Target) & isValidTarget)
						{
							info2.OverlayState = ((!isHighlightedTarget && !highlightedSources.Any((CrewSource hs) => hs.IsTargetingPart(part2))) ? OverlayState.Pulsing : OverlayState.Selected);
						}
						else
						{
							info2.OverlayState = OverlayState.Dim;
						}
						parts[part2] = info2;
					}
				}
			}
		}
		void _AddTargetLines(CrewSource crewSource)
		{
			if (crewSource.TargetedParts == null)
			{
				return;
			}
			foreach (Part target in crewSource.TargetedParts)
			{
				TargetLineState state = ((selectedSources.Count <= 0) ? ((!sourcesUnderCursor.Contains(crewSource)) ? TargetLineState.Full : TargetLineState.Selected) : (selectedSources.Contains(crewSource) ? TargetLineState.Selected : TargetLineState.Dim));
				targetLines[(crewSource.Part, target)] = state;
			}
		}
		static int _GetOverridePriority(PartType type, bool isValidTarget)
		{
			if (isValidTarget)
			{
				return type switch
				{
					PartType.Source => 0, 
					PartType.Target => 2, 
					_ => throw new ArgumentOutOfRangeException("type", type, null), 
				};
			}
			return type switch
			{
				PartType.Source => 1, 
				PartType.Target => 0, 
				_ => throw new ArgumentOutOfRangeException("type", type, null), 
			};
		}
		void _SelectUpstreamTargets(Role role)
		{
			using TempList<(Part, Part)> keys = TempList<(Part, Part)>.Alloc(targetLines.Keys);
			foreach (var (source5, target) in keys)
			{
				if (CrewSource.GetOnPart(source5)?.Role == role)
				{
					targetLines[(source5, target)] = TargetLineState.Selected;
					if (parts.TryGetValue(target, out var info))
					{
						info.OverlayState = OverlayState.Selected;
						parts[target] = info;
					}
				}
			}
		}
	}

	/// <summary>
	/// Clears the supply targets of the selected suppliers.
	/// </summary>
	private void OnClearTargetsClicked(object? sender, EventArgs e)
	{
		Ship ship = _selectedSources.FirstOrDefault()?.Ship;
		if (ship == null)
		{
			return;
		}
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(ship);
		foreach (CrewSource source in _selectedSources)
		{
			rui.ClearTargets(source);
			foreach (CrewSource mirrored in GetMirroredSources(source, excludeSelected: true))
			{
				rui.ClearTargets(mirrored);
			}
		}
		ship.RoleHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
		ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Returns the sources that are mirrors to the specified source according to the current mirror settings.
	/// </summary>
	private IEnumerable<CrewSource> GetMirroredSources(CrewSource source, bool excludeSelected)
	{
		if (source.Ship == null)
		{
			yield break;
		}
		foreach (Part part in source.Ship.Parts.GetMirroredParts(source.Part, MirrorClass.Build))
		{
			CrewSource mirrored = CrewSource.GetOnPart(part);
			if (mirrored != null && (!excludeSelected || !_selectedSources.Contains(mirrored)))
			{
				yield return mirrored;
			}
		}
	}

	/// <summary>
	/// Returns the mirrored pairs of the specified source and target pair.
	/// </summary>
	private static IEnumerable<(CrewSource MirroredSource, Part MirroredTarget)> GetMirroredSourceTargetPairs(CrewSource source, Part target)
	{
		if (source.Ship == null)
		{
			yield break;
		}
		foreach (var mirroredSourceTargetPair in source.Ship.Parts.GetMirroredSourceTargetPairs(source.Part, target, MirrorClass.Build))
		{
			Part mirroredPart = mirroredSourceTargetPair.MirroredSource;
			Part mirroredTarget = mirroredSourceTargetPair.MirroredTarget;
			CrewSource mirroredSource = CrewSource.GetOnPart(mirroredPart);
			if (mirroredSource != null)
			{
				yield return (MirroredSource: mirroredSource, MirroredTarget: mirroredTarget);
			}
		}
	}
}
