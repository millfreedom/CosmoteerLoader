using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// Allows the player to configure resource supply chains.
/// </summary>
internal class SupplyChainState : BaseResourcesState
{
	/// <summary>
	/// Stores information needed to render the overlay for the specified part.
	/// </summary>
	private struct PartOverlayInfo
	{
		public bool Highlight;

		public PartType Type;

		public bool IsProducer;

		public int OverridePriority;

		public List<ID<ResourceRules>>? ResourceTypes;

		public OverlayState OverlayState;
	}

	/// <summary>
	/// Identifies the type of part whose overlay is being rendered.
	/// </summary>
	private enum PartType
	{
		Producer,
		Consumer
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
	/// Specifies how a supply line overlay should be rendered.
	/// </summary>
	private enum SupplyLineState
	{
		Dim,
		Full,
		Selected
	}

	private readonly ResourcesToolbox _toolbox;

	private readonly List<List<ID<ResourceRules>>> _resourceTypeLists = new List<List<ID<ResourceRules>>>();

	private readonly Dictionary<Part, Wrapper<float>> _highlightOpacities = new Dictionary<Part, Wrapper<float>>();

	private readonly ImageButton _clearTargetsBtn;

	private readonly HashSet<Part> _selectedParts = new HashSet<Part>();

	private Part? _justRemovedTarget;

	protected RotRect? _frSelectionRect;

	private bool _canSelect = true;

	/// <summary>
	/// Creates a new SupplyChainState.
	/// </summary>
	public SupplyChainState(GameRoot game, ResourcesToolbox toolbox)
		: base(game)
	{
		if (toolbox == null)
		{
			throw new ArgumentNullException("toolbox");
		}
		_toolbox = toolbox;
		_clearTargetsBtn = new ImageButton(Rules.ClearSupplyTargetsIcon);
		_clearTargetsBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_clearTargetsBtn.Size = new Vector2(50f, 50f);
		_clearTargetsBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ClearTargetsTip");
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
		CullSelectedPart(ship);
		Game.Cursor = ((_selectedParts.Count > 0 && !Inputs.Game.Selection && !Inputs.Game.AppendSelection) ? Rules.SupplyChainToolSelectionCursor : Rules.SupplyChainToolCursor);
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
		if ((bool)Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection || _selectedParts.Count <= 0 || !Inputs.Game.Command.WasPressed)
		{
			return;
		}
		Part target = GetTargetPartUnderCursor(ship);
		if (target == null)
		{
			return;
		}
		using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(ship);
		if (_selectedParts.All((Part p) => !p.Rules.CanBeResourceSupplierOf(target.Rules) || ship.Metadata.IsSupplierTargetingPart(p, target)))
		{
			foreach (Part part in _selectedParts)
			{
				rui.RemoveSupplierTarget(part, target);
				foreach (var (mirroredSource, mirroredTarget) in GetMirroredSourceTargetPairs(part, target))
				{
					rui.RemoveSupplierTarget(mirroredSource, mirroredTarget);
				}
				_justRemovedTarget = target;
			}
			App.Audio.Play(Rules.RemoveSupplyTargetSound, AudioGroups.Interface);
		}
		else
		{
			foreach (Part part2 in _selectedParts)
			{
				if (ship.Metadata.IsSupplierTargetingPart(part2, target) || !part2.Rules.CanBeResourceSupplierOf(target.Rules))
				{
					continue;
				}
				rui.AddSupplierTarget(part2, target);
				foreach (var (mirroredSource2, mirroredTarget2) in GetMirroredSourceTargetPairs(part2, target))
				{
					rui.AddSupplierTarget(mirroredSource2, mirroredTarget2);
				}
			}
			App.Audio.Play(Rules.AddSupplyTargetSound, AudioGroups.Interface);
		}
		ship.ResourcesHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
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
		CullSelectedPart(ship);
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			using TempHashSet<Part> selectableParts = TempHashSet<Part>.Alloc();
			GetPartsToSelect(ship, selectableParts);
			using TempDictionary<Part, PartOverlayInfo> parts = TempDictionary<Part, PartOverlayInfo>.Alloc();
			using TempDictionary<(Part, Part), SupplyLineState> supplyLines = TempDictionary<(Part, Part), SupplyLineState>.Alloc();
			GetOverlayInfo(ship, selectableParts, parts, supplyLines);
			DrawRectHighlightOverlays(parts);
			foreach (Part part in _selectedParts)
			{
				Rules.SelectedPartNineSlice.Draw(part.Rect, Color.White);
				foreach (Part mirrored in GetMirroredParts(part, excludeSelected: true))
				{
					Rules.SelectedMirroredPartNineSlice.Draw(mirrored.Rect, Color.White);
				}
			}
			Part targetPart = (((bool)Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection) ? null : GetTargetPartUnderCursor(ship));
			if (!Game.Gui.Reacted)
			{
				if (targetPart != null && !_selectedParts.Contains(targetPart))
				{
					Rules.TentativeTargetNineSlice.Draw(targetPart.Rect, Color.White);
					foreach (Part mirrored2 in GetMirroredParts(targetPart, excludeSelected: false))
					{
						Rules.TentativeTargetNineSlice.Draw(mirrored2.Rect, Color.White);
					}
					if (_justRemovedTarget != targetPart)
					{
						foreach (Part part2 in _selectedParts)
						{
							if (ship.Metadata.IsSupplierTargetingPart(part2, targetPart) || !part2.Rules.CanBeResourceSupplierOf(targetPart.Rules))
							{
								continue;
							}
							DrawSupplyLine(part2, targetPart, Rules.TentativeSupplyLine);
							_justRemovedTarget = null;
							foreach (var (mirroredSource, mirroredTarget) in GetMirroredSourceTargetPairs(part2, targetPart))
							{
								if (!ship.Metadata.IsSupplierTargetingPart(mirroredSource, mirroredTarget))
								{
									DrawSupplyLine(mirroredSource, mirroredTarget, Rules.TentativeSupplyLine);
								}
							}
						}
					}
				}
				else
				{
					foreach (Part part3 in selectableParts)
					{
						if (_selectedParts.Contains(part3))
						{
							continue;
						}
						Rules.TentativePartNineSlice.Draw(part3.Rect, Color.White);
						foreach (Part mirrored3 in GetMirroredParts(part3, excludeSelected: true))
						{
							Rules.TentativeMirroredPartNineSlice.Draw(mirrored3.Rect, Color.White);
						}
					}
					_justRemovedTarget = null;
				}
			}
			if (Settings.ShowUnselectedResourceAssignment)
			{
				DrawSupplyLines(supplyLines, selected: false);
			}
			DrawTypeIcons(ship, parts, selected: false);
			DrawSupplyLines(supplyLines, selected: true);
			DrawTypeIcons(ship, parts, selected: true);
			RotRect? frSelectionRect = _frSelectionRect;
			if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f)
			{
				RotRect selectionRect = _frSelectionRect.Value.Regularize();
				ISprite sprite = Rules.SupplierSelectionFillSprite;
				App.Graphics.SetToMaterial(sprite);
				Color c = sprite.VertexColor * Settings.GetCurrentPlayerColor();
				App.Graphics.Draw<Quad>(new Quad(selectionRect, c, sprite.UVRect));
				ISprite sprite2 = Rules.SupplierSelectionOutlineSprite;
				App.Graphics.SetToMaterial(sprite2);
				Color c2 = sprite2.VertexColor * Settings.GetCurrentPlayerColor();
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge1, c2, sprite2.UVRect.LeftEdge));
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge2, c2, sprite2.UVRect.TopEdge));
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge3, c2, sprite2.UVRect.RightEdge));
				App.Graphics.Draw<Seg>(new Seg(selectionRect.Edge4, c2, sprite2.UVRect.BottomEdge));
			}
			if (!Game.Gui.Reacted && targetPart != null)
			{
				BaseSelectionState.DrawTextUnderCursor(_selectedParts.All((Part p) => !p.Rules.CanBeResourceSupplierOf(targetPart.Rules) || ship.Metadata.IsSupplierTargetingPart(p, targetPart)) ? Strings.GetText("ResourcesBox/RemoveSupplyLineTip") : Strings.GetText("ResourcesBox/AddSupplyLineTip"));
			}
		}
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public override void GetContextButtons(List<Widget> btns)
	{
		base.GetContextButtons(btns);
		if (_selectedParts.Count > 0)
		{
			_clearTargetsBtn.SelfInputActive = _HasSupplyTargets();
			_clearTargetsBtn.ImageSprite.Shader = (_clearTargetsBtn.SelfInputActive ? Rules.ClearSupplyTargetsIcon.Shader : WidgetRules.Instance.DisabledIconShader);
			btns.Add(_clearTargetsBtn);
		}
		bool _HasSupplyTargets()
		{
			foreach (Part part in _selectedParts)
			{
				if (part.Ship != null)
				{
					if (part.Ship.Metadata.ResourceSupplierTargets.ContainsKey(new PartSaveData(part)))
					{
						return true;
					}
					foreach (Part mirrored in GetMirroredParts(part, excludeSelected: true))
					{
						if (mirrored.Ship.Metadata.ResourceSupplierTargets.ContainsKey(new PartSaveData(mirrored)))
						{
							return true;
						}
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
		if (_selectedParts.Count > 0)
		{
			_selectedParts.Clear();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_selectedParts.Clear();
		_highlightOpacities.Clear();
	}

	/// <summary>
	/// Called when the player finishes selecting sources.
	/// </summary>
	private void OnSelectionFinished(Ship ship)
	{
		using TempHashSet<Part> parts = TempHashSet<Part>.Alloc();
		GetPartsToSelect(ship, parts);
		if (parts.Count > 0)
		{
			if (parts.Any((Part s) => !_selectedParts.Contains(s)) || (_selectedParts.Count > 1 && !Inputs.Game.AppendSelection))
			{
				if (!Inputs.Game.AppendSelection)
				{
					_selectedParts.Clear();
				}
				_selectedParts.AddRange(parts);
				App.Audio.Play(Rules.SupplierSelectSound, AudioGroups.Interface);
			}
			else if (_selectedParts.RemoveRange(parts) > 0)
			{
				App.Audio.Play(Rules.SupplierDeselectSound, AudioGroups.Interface);
			}
		}
		else if (_selectedParts.Count > 0 && !Inputs.Game.AppendSelection)
		{
			_selectedParts.Clear();
		}
	}

	/// <summary>
	/// Removes the selected part if it is no longer valid.
	/// </summary>
	private void CullSelectedPart(Ship ship)
	{
		_selectedParts.RemoveWhere((Part p) => p.Ship != ship);
	}

	/// <summary>
	/// Fills the specified collection with the parts that should be selected.
	/// </summary>
	private void GetPartsToSelect(Ship ship, HashSet<Part> parts)
	{
		if (_frSelectionRect.HasValue)
		{
			RotRect selectionRect = _frSelectionRect.Value.Regularize();
			ship.Parts.FindIntersectsWithLocalShape(selectionRect, parts, (Part p) => p.Rules.HasPossibleSupplierTargets);
		}
	}

	/// <summary>
	/// Returns the targetable part currently underneath the mouse cursor or null, dependent on the currently selected part.
	/// </summary>
	private Part? GetTargetPartUnderCursor(Ship ship)
	{
		if (_selectedParts.Count == 0)
		{
			return null;
		}
		Part part = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
		if (part != null && !_selectedParts.Contains(part) && _selectedParts.Any((Part p) => p.Rules.CanBeResourceSupplierOf(part.Rules)))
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
			Rules.PartHighlightNineSlice.Draw(part4.Rect, new Color(1f, 1f, 1f, a3.Value));
		}
		App.Graphics.StencilBufferMode = new StencilBufferMode(1, 0, 1, StencilComparison.NotEqual, StencilModification.None);
		App.Graphics.SetToMaterial(null);
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
		{
			App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f), Rules.StorageHighlightDimColor));
		}
		App.Graphics.StencilBufferMode = oldStencil;
	}

	/// <summary>
	/// Draws the supply lines from producers to consumer.
	/// </summary>
	private void DrawSupplyLines(Dictionary<(Part, Part), SupplyLineState> supplyLines, bool selected)
	{
		foreach (var (tuple2, supplyLineState2) in supplyLines)
		{
			Part producer = tuple2.Item1;
			Part consumer = tuple2.Item2;
			SupplyLineState state = supplyLineState2;
			bool isSelected = state == SupplyLineState.Selected;
			if (isSelected == selected)
			{
				DrawSupplyLine(producer, consumer, state switch
				{
					SupplyLineState.Dim => Rules.SupplyLineDim, 
					SupplyLineState.Full => Rules.SupplyLineFull, 
					SupplyLineState.Selected => Rules.SupplyLineSelected, 
					_ => throw new ArgumentOutOfRangeException(), 
				});
			}
		}
	}

	/// <summary>
	/// Draws a supply line from the specified producer to the specified consumer.
	/// </summary>
	private void DrawSupplyLine(Part producer, Part consumer, CappedLine line)
	{
		float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
		float offset = (float)App.Clock.Time * scale * Rules.SupplyLineUSpeed;
		line.Draw(consumer.LocalPhysicalCenter, producer.LocalPhysicalCenter, Color.White, scale, offset);
	}

	/// <summary>
	/// Draws the resource type icons for each part.
	/// </summary>
	private void DrawTypeIcons(Ship ship, Dictionary<Part, PartOverlayInfo> parts, bool selected)
	{
		TempDictionary<ISprite, TempList<Quad>> quadsBySprite = TempDictionary<ISprite, TempList<Quad>>.Alloc();
		float rot;
		try
		{
			rot = Sim.Camera.WorldRotation - (float)ship.WorldRotation;
			App.Graphics.SetToMaterial(Rules.OverlayBackgroundSprite);
			foreach (var (part2, info) in parts)
			{
				bool isSelected = info.OverlayState == OverlayState.Selected;
				if (isSelected == selected)
				{
					bool hasIcon;
					if (info.ResourceTypes.Count > 1)
					{
						Time interval = info.Type switch
						{
							PartType.Producer => Rules.ProducerOverlayPulseInterval, 
							PartType.Consumer => Rules.ConsumerOverlayPulseInterval, 
							_ => throw new ArgumentOutOfRangeException(), 
						};
						Time scaledTime = App.Clock.Time / interval;
						int i1 = Mathx.Wrap((int)(float)scaledTime, 0, info.ResourceTypes.Count - 1);
						int i2 = Mathx.Wrap((int)(float)scaledTime + 1, 0, info.ResourceTypes.Count - 1);
						ID<ResourceRules> rt1 = info.ResourceTypes[i1];
						ID<ResourceRules> rt2 = info.ResourceTypes[i2];
						float a = 1f - Mathx.EaseInOut(0f, 1f, Mathx.InverseLerp(0.05f, 0.95f, (float)Mathx.Wrap(scaledTime, 0.0, 1.0)));
						Color c1 = new Color(1f, 1f, 1f, a);
						Color c2 = new Color(1f, 1f, 1f, 1f - a);
						hasIcon = _QueueIcon(rt1, part2, info, c1) | _QueueIcon(rt2, part2, info, c2);
					}
					else
					{
						hasIcon = _QueueIcon(info.ResourceTypes[0], part2, info, Color.White);
					}
					if (hasIcon)
					{
						Rect r = Rect.CenteredOn(part2.LocalPhysicalCenter, Rules.OverlayBackgroundSprite.Size * Mathx.Sqrt(Sim.Camera.WorldUniformScale));
						App.Graphics.Draw<Quad>(new Quad(r, rot, Rules.OverlayBackgroundSprite));
					}
				}
			}
			foreach (var (sprite2, list) in quadsBySprite)
			{
				App.Graphics.SetToMaterial(sprite2);
				foreach (Quad item in list)
				{
					Quad quad = item;
					App.Graphics.Draw(in quad);
				}
				list.Dispose();
			}
		}
		finally
		{
			if (quadsBySprite != null)
			{
				((IDisposable)quadsBySprite).Dispose();
			}
		}
		bool _QueueIcon(ID<ResourceRules> id, Part part3, PartOverlayInfo partOverlayInfo2, Color colorFactor)
		{
			ISprite overlay = ((id == ResourceRules.Stackable) ? Rules.GenericTypeOverlay : id.GetResourceRules().Overlay);
			if (overlay == null)
			{
				return false;
			}
			Color c3 = partOverlayInfo2.OverlayState switch
			{
				OverlayState.Dim => partOverlayInfo2.Type switch
				{
					PartType.Producer => Rules.ProducerOverlayDimColor, 
					PartType.Consumer => Rules.ConsumerOverlayDimColor, 
					_ => throw new ArgumentOutOfRangeException(), 
				}, 
				OverlayState.Pulsing => partOverlayInfo2.Type switch
				{
					PartType.Producer => Color.LerpHSVA(in Rules.ProducerOverlayPulsingColorRange.Min, in Rules.ProducerOverlayPulsingColorRange.Max, Mathx.Wave(App.Clock.Time, Rules.ProducerOverlayPulseInterval)), 
					PartType.Consumer => Color.LerpHSVA(in Rules.ConsumerOverlayPulsingColorRange.Min, in Rules.ConsumerOverlayPulsingColorRange.Max, Mathx.Wave(App.Clock.Time, Rules.ConsumerOverlayPulseInterval)), 
					_ => throw new ArgumentOutOfRangeException(), 
				}, 
				OverlayState.Selected => partOverlayInfo2.Type switch
				{
					PartType.Producer => Rules.ProducerOverlaySelectedColor, 
					PartType.Consumer => Rules.ConsumerOverlaySelectedColor, 
					_ => throw new ArgumentOutOfRangeException(), 
				}, 
				_ => throw new ArgumentOutOfRangeException(), 
			};
			Rect r2 = Rect.CenteredOn(part3.LocalPhysicalCenter, overlay.Size * Mathx.Sqrt(Sim.Camera.WorldUniformScale));
			Quad quad2 = new Quad(r2, rot, overlay);
			quad2.MultiplyColor(c3 * colorFactor);
			if (!quadsBySprite.TryGetValue(overlay, out TempList<Quad> list2))
			{
				quadsBySprite.Add(overlay, list2 = TempList<Quad>.Alloc());
			}
			list2.Add(quad2);
			return true;
		}
	}

	/// <summary>
	/// Outputs the information needed to render the overlays.
	/// </summary>
	private void GetOverlayInfo(Ship ship, HashSet<Part> producersInRect, Dictionary<Part, PartOverlayInfo> parts, Dictionary<(Part Producer, Part Consumer), SupplyLineState> supplyLines)
	{
		int nextResourceListIndex = 0;
		RotRect shipViewRect = ship.TransformShapeFromWorld(Sim.WorldViewRect);
		TempHashSet<Part> selectedParts = TempHashSet<Part>.Alloc();
		TempHashSet<Part> highlightedParts;
		TempHashSet<Part> producersUnderCursor;
		try
		{
			if (!_toolbox.HoveredResourceType.HasValue && _selectedParts.Count > 0 && !Inputs.Game.AppendSelection && !Inputs.Game.Selection)
			{
				foreach (Part part in _selectedParts)
				{
					selectedParts.Add(part);
					selectedParts.AddRange(GetMirroredParts(part, excludeSelected: true));
				}
			}
			highlightedParts = TempHashSet<Part>.Alloc();
			try
			{
				if (selectedParts.Count > 0)
				{
					highlightedParts.AddRange(selectedParts);
				}
				else
				{
					foreach (Part part2 in producersInRect)
					{
						highlightedParts.Add(part2);
						highlightedParts.AddRange(GetMirroredParts(part2, excludeSelected: false));
					}
				}
				producersUnderCursor = TempHashSet<Part>.Alloc();
				try
				{
					foreach (Part part3 in producersInRect)
					{
						producersUnderCursor.Add(part3);
						producersUnderCursor.AddRange(GetMirroredParts(part3, excludeSelected: false));
					}
					foreach (Part part4 in ship.Parts)
					{
						HashSet<ID<ResourceRules>> supplierTypes = part4.Rules.CanBeResourceSupplierForTypes;
						if (supplierTypes != null && supplierTypes.Count > 0)
						{
							foreach (ID<ResourceRules> type in supplierTypes)
							{
								_AddPart(part4, PartType.Producer, type);
							}
							_AddSupplyLines(part4);
						}
						HashSet<ID<ResourceRules>> targetTypes = part4.Rules.CanBeResourceSupplierTargetForTypes;
						if (targetTypes == null || targetTypes.Count <= 0)
						{
							continue;
						}
						foreach (ID<ResourceRules> type2 in targetTypes)
						{
							_AddPart(part4, PartType.Consumer, type2);
						}
					}
					ID<ResourceRules>? hoveredResourceType = _toolbox.HoveredResourceType;
					if (hoveredResourceType.HasValue)
					{
						ID<ResourceRules> hoveredType = hoveredResourceType.GetValueOrDefault();
						_SelectUpstreamConsumers(hoveredType);
						_SelectDownstreamSuppliers(hoveredType);
					}
				}
				finally
				{
					if (producersUnderCursor != null)
					{
						((IDisposable)producersUnderCursor).Dispose();
					}
				}
			}
			finally
			{
				if (highlightedParts != null)
				{
					((IDisposable)highlightedParts).Dispose();
				}
			}
		}
		finally
		{
			if (selectedParts != null)
			{
				((IDisposable)selectedParts).Dispose();
			}
		}
		void _AddPart(Part part5, PartType partType, ID<ResourceRules> resourceType)
		{
			if (!shipViewRect.IntersectsWith((Rect)part5.Rect))
			{
				return;
			}
			if (resourceType != ResourceRules.Stackable)
			{
				ResourceRules rr = resourceType.GetResourceRules();
				if (!rr.IsStackable && ((partType == PartType.Consumer && !ship.Rules.SupplierPartsByType.ContainsKey(resourceType)) || (partType == PartType.Producer && !ship.Rules.ConsumerPartsByType.ContainsKey(resourceType))))
				{
					return;
				}
			}
			bool isHighlightedTarget = highlightedParts.Count > 0 && !highlightedParts.Contains(part5) && highlightedParts.Any((Part hp) => ship.Metadata.IsSupplierTargetingPart(hp, part5));
			if ((selectedParts.Count != 0 || isHighlightedTarget) && !selectedParts.Contains(part5))
			{
				bool isValidTarget = partType == PartType.Consumer && highlightedParts.Any((Part p) => p.Rules.CanBeResourceSupplierOf(part5.Rules) && p.Rules.CanBeResourceSupplierForType(resourceType));
				int overridePriority = _GetOverridePriority(partType, isValidTarget);
				if (!parts.TryGetValue(part5, out var existing) || overridePriority > existing.OverridePriority)
				{
					PartOverlayInfo info = default;
					info.IsProducer = existing.IsProducer || partType == PartType.Producer;
					info.Highlight = ((_selectedParts.Count > 0) ? ((partType == PartType.Consumer) & isValidTarget) : info.IsProducer);
					info.Type = partType;
					info.OverridePriority = overridePriority;
					info.ResourceTypes = existing.ResourceTypes ?? _AllocResourceList();
					info.ResourceTypes.Clear();
					info.ResourceTypes.Add(resourceType);
					if ((partType == PartType.Consumer) & isValidTarget)
					{
						info.OverlayState = ((!isHighlightedTarget && !highlightedParts.Any((Part hp) => ship.Metadata.IsSupplierTargetingPart(hp, part5))) ? OverlayState.Pulsing : OverlayState.Selected);
					}
					else
					{
						info.OverlayState = OverlayState.Dim;
					}
					parts[part5] = info;
				}
				else if (partType == existing.Type && overridePriority == existing.OverridePriority)
				{
					existing.ResourceTypes.Add(resourceType);
				}
				return;
			}
			int overridePriority2 = _GetOverridePriority(partType, isValidTarget: false);
			if (parts.TryGetValue(part5, out var existing2) && overridePriority2 <= existing2.OverridePriority)
			{
				if (partType == existing2.Type && overridePriority2 == existing2.OverridePriority)
				{
					existing2.ResourceTypes.Add(resourceType);
				}
				return;
			}
			PartOverlayInfo info2 = default;
			info2.Highlight = partType == PartType.Producer;
			info2.Type = partType;
			info2.IsProducer = existing2.IsProducer || partType == PartType.Producer;
			info2.OverridePriority = overridePriority2;
			info2.ResourceTypes = existing2.ResourceTypes ?? _AllocResourceList();
			info2.ResourceTypes.Clear();
			info2.ResourceTypes.Add(resourceType);
			ID<ResourceRules>? hoveredResourceType2 = _toolbox.HoveredResourceType;
			if (hoveredResourceType2.HasValue)
			{
				ID<ResourceRules> rt = hoveredResourceType2.GetValueOrDefault();
				if (rt == resourceType)
				{
					info2.OverlayState = OverlayState.Selected;
					goto IL_0223;
				}
			}
			if (selectedParts.Contains(part5) || producersUnderCursor.Contains(part5))
			{
				info2.OverlayState = OverlayState.Selected;
			}
			else if (partType == PartType.Producer)
			{
				info2.OverlayState = OverlayState.Pulsing;
			}
			else
			{
				info2.OverlayState = OverlayState.Dim;
			}
			goto IL_0223;
			IL_0223:
			parts[part5] = info2;
		}
		void _AddSupplyLines(Part producer)
		{
			if (ship.Metadata.ResourceSupplierTargets.TryGetValues(new PartSaveData(producer), out IReadOnlyCollection<PartSaveData> targets))
			{
				foreach (PartSaveData targetPSD in targets)
				{
					Part target = ship.Parts.GetExactPart(targetPSD);
					if (target != null)
					{
						SupplyLineState state = ((selectedParts.Count > 0) ? (selectedParts.Contains(producer) ? SupplyLineState.Selected : SupplyLineState.Dim) : ((!producersUnderCursor.Contains(producer)) ? SupplyLineState.Full : SupplyLineState.Selected));
						supplyLines[(producer, target)] = state;
					}
				}
			}
		}
		List<ID<ResourceRules>> _AllocResourceList()
		{
			if (nextResourceListIndex < _resourceTypeLists.Count)
			{
				return _resourceTypeLists[nextResourceListIndex++];
			}
			List<ID<ResourceRules>> list = new List<ID<ResourceRules>>();
			_resourceTypeLists.Add(list);
			nextResourceListIndex++;
			return list;
		}
		static int _GetOverridePriority(PartType partType, bool isValidTarget)
		{
			if (isValidTarget)
			{
				return partType switch
				{
					PartType.Producer => 0, 
					PartType.Consumer => 2, 
					_ => throw new ArgumentOutOfRangeException("type", partType, null), 
				};
			}
			return partType switch
			{
				PartType.Producer => 1, 
				PartType.Consumer => 0, 
				_ => throw new ArgumentOutOfRangeException("type", partType, null), 
			};
		}
		void _SelectDownstreamSuppliers(ID<ResourceRules> resourceType)
		{
			using TempHashSet<Part> legalConsumers = TempHashSet<Part>.Alloc();
			using TempHashSet<(Part, Part)> selected = TempHashSet<(Part, Part)>.Alloc();
			using TempList<(Part, Part)> keys = TempList<(Part, Part)>.Alloc(supplyLines.Keys);
			bool modified;
			do
			{
				modified = false;
				foreach (var (producer, consumer) in keys)
				{
					if (!selected.Contains((producer, consumer)) && (consumer.Rules.CanBeResourceSupplierTargetForType(resourceType) || legalConsumers.Contains(consumer)) && producer.Rules.CanBeResourceSupplierForType(resourceType))
					{
						supplyLines[(producer, consumer)] = SupplyLineState.Selected;
						selected.Add((producer, consumer));
						modified = true;
						if (producer.Rules.CanBeResourceSupplierTargetForType(resourceType))
						{
							legalConsumers.Add(producer);
						}
						if (parts.TryGetValue(producer, out var info))
						{
							info.OverlayState = OverlayState.Selected;
							if (info.ResourceTypes.Count != 1 || info.ResourceTypes[0] != ResourceRules.Stackable)
							{
								info.ResourceTypes.Clear();
								info.ResourceTypes.Add(resourceType);
							}
							parts[producer] = info;
						}
					}
				}
			}
			while (modified);
		}
		void _SelectUpstreamConsumers(ID<ResourceRules> resourceType)
		{
			using TempHashSet<Part> legalSuppliers = TempHashSet<Part>.Alloc();
			using TempHashSet<(Part, Part)> selected = TempHashSet<(Part, Part)>.Alloc();
			using TempList<(Part, Part)> keys = TempList<(Part, Part)>.Alloc(supplyLines.Keys);
			bool modified;
			do
			{
				modified = false;
				foreach (var (producer, consumer) in keys)
				{
					if (!selected.Contains((producer, consumer)) && (producer.Rules.CanBeResourceSupplierForType(resourceType) || legalSuppliers.Contains(producer)) && consumer.Rules.CanBeResourceSupplierTargetForType(resourceType))
					{
						supplyLines[(producer, consumer)] = SupplyLineState.Selected;
						selected.Add((producer, consumer));
						modified = true;
						if (consumer.Rules.CanBeResourceSupplierForType(resourceType))
						{
							legalSuppliers.Add(consumer);
						}
						if (parts.TryGetValue(consumer, out var info))
						{
							info.OverlayState = OverlayState.Selected;
							if (info.ResourceTypes.Count != 1 || info.ResourceTypes[0] != ResourceRules.Stackable)
							{
								info.ResourceTypes.Clear();
								info.ResourceTypes.Add(resourceType);
							}
							parts[consumer] = info;
						}
					}
				}
			}
			while (modified);
		}
	}

	/// <summary>
	/// Clears the supply targets of the selected suppliers.
	/// </summary>
	private void OnClearTargetsClicked(object? sender, EventArgs e)
	{
		Ship ship = _selectedParts.FirstOrDefault()?.Ship;
		if (ship == null)
		{
			return;
		}
		using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(ship);
		foreach (Part part in _selectedParts)
		{
			rui.ClearSupplierTargets(part);
			foreach (Part mirrored in GetMirroredParts(part, excludeSelected: true))
			{
				rui.ClearSupplierTargets(mirrored);
			}
		}
		ship.ResourcesHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
		ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Returns the parts that are mirrors to the specified part according to the current mirror settings.
	/// </summary>
	private IEnumerable<Part> GetMirroredParts(Part part, bool excludeSelected)
	{
		if (part.Ship == null)
		{
			yield break;
		}
		foreach (Part p in part.Ship.Parts.GetMirroredParts(part, MirrorClass.Build))
		{
			if (!excludeSelected || !_selectedParts.Contains(p))
			{
				yield return p;
			}
		}
	}

	/// <summary>
	/// Returns the mirrored pairs of the specified source and target pair.
	/// </summary>
	private static IEnumerable<(Part MirroredSource, Part MirroredTarget)> GetMirroredSourceTargetPairs(Part source, Part target)
	{
		return source.Ship?.Parts.GetMirroredSourceTargetPairs(source, target, MirrorClass.Build) ?? Enumerable.Empty<(Part, Part)>();
	}
}
