using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace MilitorQueen
{
    /// <summary>A button that shows a group of three mechs or a single one, drawn from the textures of the mechs themselves.</summary>
    public class Command_Swarm : Command_ActionWithCooldown
    {
        private const float MechScale = 0.62f;

        // Offsets from the center, relative to the button. The last one is in front.
        private static readonly Vector2[] Places = { new Vector2(-0.23f, -0.1f), new Vector2(0.23f, -0.1f), new Vector2(0f, 0.04f) };

        /// <summary>Left, right and front mech, or only one.</summary>
        public readonly List<PawnKindDef> mechs = new List<PawnKindDef>();

        /// <summary>With fewer than three kinds, they repeat. With single, only the first one shows.</summary>
        public Command_Swarm(List<PawnKindDef> kinds, bool single = false)
        {
            if (single)
            {
                mechs.Add(kinds[0]);
                icon = kinds[0].race.uiIcon;
                return;
            }
            // The middle kind goes to the front.
            foreach (int i in new[] { 0, 2, 1 })
            {
                mechs.Add(kinds[i % kinds.Count]);
            }
            icon = mechs[2].race.uiIcon;
        }

        public override void DrawIcon(Rect rect, Material buttonMat, GizmoRenderParms parms)
        {
            if (mechs.Count == 1)
            {
                base.DrawIcon(rect, buttonMat, parms);
                return;
            }
            Texture original = icon;
            for (int i = 0; i < Places.Length; i++)
            {
                icon = mechs[i].race.uiIcon;
                var place = new Rect(Vector2.zero, rect.size * MechScale)
                {
                    center = rect.center + Places[i] * rect.size
                };
                base.DrawIcon(place, buttonMat, parms);
            }
            icon = original;
        }
    }
}
