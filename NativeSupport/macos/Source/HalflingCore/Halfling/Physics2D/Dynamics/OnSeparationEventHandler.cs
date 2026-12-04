using Halfling.Physics2D.Dynamics.Contacts;

namespace Halfling.Physics2D.Dynamics;

public delegate void OnSeparationEventHandler(Fixture sender, Fixture other, Contact contact);
