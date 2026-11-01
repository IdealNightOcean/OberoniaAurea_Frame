using OberoniaAurea_Frame.Utility;
using RimWorld;
using Verse;

namespace OberoniaAurea_Frame;

/// <summary>
/// 情境型想法，激活时给予 <see cref="Hediff"/>。
/// </summary>
public class Thought_SituationalGiveHediff : Thought_Situational
{
    /// <inheritdoc/>
    protected override void Notify_BecameActive()
    {
        base.Notify_BecameActive();
        pawn.health.AddHediff(def.hediff);
    }

    /// <inheritdoc/>
    protected override void Notify_BecameInactive()
    {
        base.Notify_BecameInactive();
        pawn.RemoveFirstHediffOfDef(def.hediff);
    }
}