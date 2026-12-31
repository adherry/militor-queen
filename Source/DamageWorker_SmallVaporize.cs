using System.Collections.Generic;
using RimWorld;
using Verse;

namespace MilitorQueen
{
    /// <summary>
    /// Vaporize for small blasts. The vanilla worker always plays the effects of the big one; here they come from the
    /// explosionCenterEffecter of the damage def.
    /// </summary>
    public class DamageWorker_SmallVaporize : DamageWorker_AddInjury
    {
        private static readonly FloatRange FireSizeRange = new FloatRange(0.4f, 0.8f);

        public override void ExplosionAffectCell(Explosion explosion, IntVec3 c, List<Thing> damagedThings, List<Thing> ignoredThings, bool canThrowMotes)
        {
            c.GetFirstThing(explosion.Map, ThingDefOf.Filth_FireFoam)?.Destroy();
            base.ExplosionAffectCell(explosion, c, damagedThings, ignoredThings, canThrowMotes);
            FireUtility.TryStartFireIn(c, explosion.Map, FireSizeRange.RandomInRange, explosion.instigator);
            FleckMaker.ThrowSmoke(c.ToVector3Shifted(), explosion.Map, 1.5f);
        }
    }
}
