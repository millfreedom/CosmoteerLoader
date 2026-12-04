namespace Cosmoteer.Input;

/// <summary>
/// Contains the list of input contexts.
/// </summary>
internal static class InputContexts
{
	public static readonly InputContext GLOBAL = new InputContext();

	public static readonly InputContext DIALOG = new InputContext(GLOBAL);

	public static readonly InputContext CHAT = new InputContext(GLOBAL);

	public static readonly InputContext GAME = new InputContext(GLOBAL);

	public static readonly InputContext SIM = new InputContext(GAME);

	public static readonly InputContext SELECTION_STATE = new InputContext(SIM);

	public static readonly InputContext COMMAND = new InputContext(SIM);

	public static readonly InputContext SHIP_CONTROL = new InputContext(COMMAND);

	public static readonly InputContext RTS_CONTROL = new InputContext(SHIP_CONTROL);

	public static readonly InputContext DIRECT_CONTROL = new InputContext(SHIP_CONTROL);

	public static readonly InputContext PARTS_CONTROL = new InputContext(COMMAND);

	public static readonly InputContext ADJUST_RANGE_ARC = new InputContext(PARTS_CONTROL, SELECTION_STATE);

	public static readonly InputContext ATTACK_COMMAND = new InputContext(SHIP_CONTROL);

	public static readonly InputContext FOLLOW_COMMAND = new InputContext(SHIP_CONTROL);

	public static readonly InputContext SALVAGE_COLLECT = new InputContext(SHIP_CONTROL);

	public static readonly InputContext TOOLBOX = new InputContext(SIM, SELECTION_STATE);

	public static readonly InputContext DESIGN = new InputContext(TOOLBOX);

	public static readonly InputContext BUILD = new InputContext(DESIGN);

	public static readonly InputContext PAINT = new InputContext(DESIGN);

	public static readonly InputContext SELECT_TOOL = new InputContext(DESIGN);

	public static readonly InputContext PART_TOOL = new InputContext(DESIGN);

	public static readonly InputContext DOOR_TOOL = new InputContext(DESIGN);

	public static readonly InputContext CREW = new InputContext(TOOLBOX);

	public static readonly InputContext RESOURCES = new InputContext(TOOLBOX);

	public static readonly InputContext SET_RESOURCE_TYPE_TOOL = new InputContext(RESOURCES);

	public static readonly InputContext MOVE_RESOURCES_TOOL = new InputContext(RESOURCES);

	public static readonly InputContext TRANSFER = new InputContext(TOOLBOX);

	public static readonly InputContext PLACE_SHIP = new InputContext(SIM);

	public static readonly InputContext PLACE_FTL_GATE = new InputContext(PLACE_SHIP);

	public static readonly InputContext PLACE_PLANET = new InputContext(SIM);

	public static readonly InputContext MAP = new InputContext(GAME);

	public static readonly InputContext EDIT_NODE_TOOL = new InputContext(MAP);

	public static readonly InputContext SET_NEBULA_TOOL = new InputContext(SELECTION_STATE);
}
