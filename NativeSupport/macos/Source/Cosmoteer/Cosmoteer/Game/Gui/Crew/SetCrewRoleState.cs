using System;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// A selection state that allows players click on crew rooms to set their role.
/// </summary>
internal class SetCrewRoleState : BaseCrewState
{
	private readonly HashSet<CrewSource> _clickedSources = new HashSet<CrewSource>();

	/// <summary>
	/// Ges the role that is set by this state.
	/// </summary>
	public Role Role { get; }

	/// <summary>
	/// Creates a SetCrewRoleState for the specified role.
	/// </summary>
	public SetCrewRoleState(GameRoot game, Role role)
		: base(game)
	{
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		Role = role;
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
		Game.Cursor = Rules.SetCrewRoleCursor;
		if ((bool)Inputs.Game.UseTool)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(ship))
			{
				foreach (CrewSource source in GetActionableCrewSources(ship))
				{
					if (_clickedSources.Add(source))
					{
						rui.SetCrewSourceRole(source, Role);
					}
				}
				if (rui.HasModifications)
				{
					ship.RoleHistory.RegisterUpdate(rui);
					Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					ship.Metadata.HasUnsavedChanges = true;
					App.Audio.Play(Rules.SetCrewRoleSound, AudioGroups.Interface);
				}
				return;
			}
		}
		_clickedSources.Clear();
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		if (Game.Gui.Reacted)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			using TempList<CrewSource> sources = TempList<CrewSource>.Alloc(GetActionableCrewSources(ship));
			foreach (CrewSource source in sources)
			{
				foreach (CrewSoul c in source.AssignedCrew)
				{
					Circle circle = new Circle(c.Form.GetVisualLocationOnShip(ship), c.Rules.Radius);
					if (source.Role == Role)
					{
						DrawLine(circle, source.Part.Rect, Rules.SquadCrewDimLine);
						DrawCrewCircle(c, Rules.SquadCrewDimCircle, Color.White);
					}
					else
					{
						DrawLine(circle, source.Part.Rect, Rules.SquadCrewLine);
						DrawCrewCircle(c, Rules.SquadCrewCircle, Color.White);
					}
				}
			}
			foreach (CrewSource source2 in sources)
			{
				if (source2.Role == Role)
				{
					Rules.AlreadySetCrewRoleNineSlice.Draw(source2.Part.Rect, Color.White);
				}
				else
				{
					Rules.SetCrewRoleNineSlice.Draw(source2.Part.Rect, Color.White);
				}
			}
		}
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
		{
			Vector2 offset = new Vector2(16f, 16f) * GuiRoot.GlobalUIScale;
			Vector2 size = Rules.RoleCursorSprite.Size * GuiRoot.GlobalUIScale;
			Rect r = new Rect((Vector2)App.Mouse.Location + offset, in size);
			Quad quad = new Quad(r, Rules.RoleCursorSprite);
			quad.MultiplyColor(Role.Color.Displayed);
			App.Graphics.SetToMaterial(Rules.RoleCursorSprite);
			App.Graphics.Draw(in quad);
		}
	}

	/// <summary>
	/// Returns the crew source under the mouse cursor, including any mirrors of it.
	/// </summary>
	private IEnumerable<CrewSource> GetActionableCrewSources(Ship ship)
	{
		CrewSource source = GetSourceUnderCursor(ship);
		if (source == null)
		{
			yield break;
		}
		yield return source;
		foreach (Part mirrored in BaseCrewState.GetMirroredParts(source.Part))
		{
			CrewSource mirroredSource = CrewSource.GetOnPart(mirrored);
			if (mirroredSource != null)
			{
				yield return mirroredSource;
			}
		}
	}
}
