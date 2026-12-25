using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace MilitorQueen
{
    public class CompDistanceMechCarrier : CompMechCarrier
    {
        public new CompProperties_DistanceMechCarrier Props => (CompProperties_DistanceMechCarrier)props;

        /// <summary>Distance in cells to the closest visible threat, null if there is none.</summary>
        public float? EnemyDistance()
        {
            if (!(parent is Pawn { Spawned: true } pawn))
            {
                return null;
            }
            float? closest = null;
            foreach (IAttackTarget target in pawn.Map.attackTargetsCache.GetPotentialTargetsFor(pawn))
            {
                if (GenHostility.IsActiveThreatTo(target, pawn.Faction))
                {
                    float distance = pawn.Position.DistanceTo(target.Thing.Position);
                    if (closest == null || distance < closest)
                    {
                        closest = distance;
                    }
                }
            }
            // The AI also attacks things that are no threat, such as buildings.
            if (closest == null && pawn.mindState.enemyTarget is { Spawned: true } enemy && enemy.Map == pawn.Map)
            {
                closest = pawn.Position.DistanceTo(enemy.Position);
            }
            return closest;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
            {
                // The vanilla text names a single kind of mech.
                if (Props.summons.Count > 1 && gizmo is Command_ActionWithCooldown release)
                {
                    release.defaultLabel = "MQ_ReleaseSwarm".Translate();
                    release.defaultDesc = "MQ_ReleaseSwarmDesc".Translate(Props.maxPawnsToSpawn, Props.costPerPawn, Props.fixedIngredient.label);
                }
                yield return gizmo;
            }
        }
    }
}
