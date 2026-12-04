using Halfling.Physics2D.Dynamics.Contacts;

namespace Halfling.Physics2D.Dynamics;

public delegate void PostSolveDelegate(Contact contact, ContactVelocityConstraint impulse);
