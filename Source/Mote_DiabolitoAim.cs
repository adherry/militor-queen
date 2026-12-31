using UnityEngine;
using Verse;

namespace MilitorQueen
{
    /// <summary>
    /// The aiming beam, starting at the small cannon. The texture is empty at its start, which leaves a gap that fits the
    /// diabolus (1.5 cells or more). Beginning further back closes it; the far end stays where it is.
    /// </summary>
    public class Mote_DiabolitoAim : MoteDualAttached
    {
        public const float StartOffset = -1.3f;

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            if (link1.Target.HasThing && link1.Target.Thing.Spawned && link2.Linked)
            {
                link2.UpdateDrawPos();
                Vector3 direction = (link2.LastDrawPos - link1.Target.Thing.DrawPos).Yto0().normalized;
                link1.UpdateTarget(link1.Target, direction * StartOffset);
            }
            base.DrawAt(drawLoc, flip);
        }
    }
}
