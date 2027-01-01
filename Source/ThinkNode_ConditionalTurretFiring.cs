using RimWorld;
using Verse;
using Verse.AI;

namespace MilitorQueen
{
    /// <summary>
    /// The turret finds targets by itself, often long before the AI does: while walking or smashing a building, it only looks
    /// for one every few seconds.
    /// </summary>
    public class ThinkNode_ConditionalTurretFiring : ThinkNode_Conditional
    {
        /// <summary>Long enough to cover the time between two shots.</summary>
        public int maxTicksAgo = 200;

        public override ThinkNode DeepCopy(bool resolve = true)
        {
            var copy = (ThinkNode_ConditionalTurretFiring)base.DeepCopy(resolve);
            copy.maxTicksAgo = maxTicksAgo;
            return copy;
        }

        protected override bool Satisfied(Pawn pawn)
        {
            return pawn.TryGetComp<CompTurretGun>() is { } turret
                && turret.LastAttackedTarget.Thing is { Spawned: true } target && target.Map == pawn.Map
                && Find.TickManager.TicksGame - turret.LastAttackTargetTick <= maxTicksAgo;
        }
    }
}
