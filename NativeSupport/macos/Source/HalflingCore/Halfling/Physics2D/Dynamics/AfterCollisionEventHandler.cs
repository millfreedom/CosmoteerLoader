using Halfling.Physics2D.Dynamics.Contacts;

namespace Halfling.Physics2D.Dynamics;

public delegate void AfterCollisionEventHandler(Fixture sender, Fixture other, Contact contact, ContactVelocityConstraint impulse);
