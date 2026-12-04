using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Dynamics.Contacts;

namespace Halfling.Physics2D.Dynamics;

public delegate void PreSolveDelegate(Contact contact, ref Manifold oldManifold);
