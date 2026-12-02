using RimWorld;
using RimWorld.QuestGen;
using System.Linq;
using Verse;

namespace OberoniaAurea_Frame;

/// <summary>
/// 统一影响全部派系关系
/// </summary>
public class QuestNode_AllFactionsGoodwillChange : QuestNode
{
    /// <summary>
    /// 输入信号。
    /// </summary>
    [NoTranslate]
    public SlateRef<string> inSignal;

    /// <summary>
    /// 好感度变化数值。
    /// </summary>
    public SlateRef<int> goodwillChange;
    /// <summary>
    /// 关联的历史事件定义。
    /// </summary>
    public SlateRef<HistoryEventDef> historyEvent;
    /// <summary>
    /// 是否可以发送消息。
    /// </summary>
    public SlateRef<bool> canSendMessage = true;
    /// <summary>
    /// 是否可以发送敌对信函。
    /// </summary>
    public SlateRef<bool> canSendHostilityLetter = true;

    /// <summary>
    /// 是否可作用于盟友。
    /// </summary>
    public SlateRef<bool> canApplyOnAlly = true;
    /// <summary>
    /// 是否可作用于中立派系。
    /// </summary>
    public SlateRef<bool> canApplyOnNeutral = true;
    /// <summary>
    /// 是否可作用于敌对派系。
    /// </summary>
    public SlateRef<bool> canApplyOnHostile = true;

    /// <inheritdoc/>
    protected override bool TestRunInt(Slate slate) => true;

    /// <inheritdoc/>
    protected override void RunInt()
    {
        Slate slate = QuestGen.slate;
        QuestPart_AllFactionsGoodwillChange questPart_AllFactionsGoodwillChange = new()
        {
            inSignal = QuestGenUtility.HardcodedSignalWithQuestID(inSignal.GetValue(slate)) ?? slate.Get<string>("inSignal"),
            goodwillChange = goodwillChange.GetValue(slate),
            historyEvent = historyEvent.GetValue(slate),
            canSendMessage = canSendMessage.GetValue(slate),
            canSendHostilityLetter = canSendHostilityLetter.GetValue(slate),

            canApplyOnAlly = canApplyOnAlly.GetValue(slate),
            canApplyOnNeutral = canApplyOnNeutral.GetValue(slate),
            canApplyOnHostile = canApplyOnHostile.GetValue(slate)
        };
        QuestGen.quest.AddPart(questPart_AllFactionsGoodwillChange);
    }
}

/// <summary> 
/// 任务部件：统一影响全部派系关系。 
/// </summary>
public class QuestPart_AllFactionsGoodwillChange : QuestPart
{
    /// <summary>
    /// 输入信号。
    /// </summary>
    public string inSignal;

    /// <summary>
    /// 好感度变化数值。
    /// </summary>
    public int goodwillChange;
    /// <summary>
    /// 关联的历史事件定义。
    /// </summary>
    public HistoryEventDef historyEvent;
    /// <summary>
    /// 是否可以发送消息。
    /// </summary>
    public bool canSendMessage = true;
    /// <summary>
    /// 是否可以发送敌对信函。
    /// </summary>
    public bool canSendHostilityLetter = true;

    /// <summary>
    /// 是否可作用于盟友。
    /// </summary>
    public bool canApplyOnAlly = true;
    /// <summary>
    /// 是否可作用于中立派系。
    /// </summary>
    public bool canApplyOnNeutral = true;
    /// <summary>
    /// 是否可作用于敌对派系。
    /// </summary>
    public bool canApplyOnHostile = true;

    /// <inheritdoc/>
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref historyEvent, nameof(historyEvent));
        Scribe_Values.Look(ref inSignal, nameof(inSignal));
        Scribe_Values.Look(ref goodwillChange, nameof(goodwillChange), 0);

        Scribe_Values.Look(ref canSendMessage, nameof(canSendMessage), defaultValue: true);
        Scribe_Values.Look(ref canSendHostilityLetter, nameof(canSendHostilityLetter), defaultValue: true);

        Scribe_Values.Look(ref canApplyOnAlly, nameof(canApplyOnAlly), defaultValue: true);
        Scribe_Values.Look(ref canApplyOnNeutral, nameof(canApplyOnNeutral), defaultValue: true);
        Scribe_Values.Look(ref canApplyOnHostile, nameof(canApplyOnHostile), defaultValue: true);
    }

    /// <summary>
    /// 清理任务部件数据
    /// </summary>
    public override void Cleanup()
    {
        base.Cleanup();
        inSignal = null;
        historyEvent = null;
        goodwillChange = 0;

        quest?.RemovePart(this);
    }

    /// <summary>
    /// 处理任务信号，统一影响全部派系关系
    /// </summary>
    public override void Notify_QuestSignalReceived(Signal signal)
    {
        base.Notify_QuestSignalReceived(signal);
        if (signal.tag == inSignal)
        {
            Faction player = Faction.OfPlayer;
            foreach (Faction faction in Find.FactionManager.AllFactionsListForReading.Where(IsAvailableFaction))
            {
                faction.TryAffectGoodwillWith(player, goodwillChange, canSendMessage, canSendHostilityLetter, historyEvent);
            }
        }
    }

    /// <summary>
    /// 判断派系是否可用于关系变更
    /// </summary>
    protected virtual bool IsAvailableFaction(Faction faction)
    {
        if (faction.defeated || !faction.HasGoodwill)
        {
            return false;
        }
        if (faction == Faction.OfPlayer)
        {
            return false;
        }
        return faction.PlayerRelationKind switch
        {
            FactionRelationKind.Ally => canApplyOnAlly,
            FactionRelationKind.Neutral => canApplyOnNeutral,
            FactionRelationKind.Hostile => canApplyOnHostile,
            _ => true,
        };
    }
}
