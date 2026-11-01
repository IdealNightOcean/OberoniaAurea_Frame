using OberoniaAurea_Frame.DataLibrary;
using OberoniaAurea_Frame.Utility;
using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace OberoniaAurea_Frame;

/// <summary> 
/// 类型化物品交易的组件属性。 
/// </summary>
public class WorldObjectCompProperties_CategoryTradeRequestComp : WorldObjectCompProperties
{
    /// <summary>
    /// 创建类型化物品交易请求组件属性。
    /// </summary>
    public WorldObjectCompProperties_CategoryTradeRequestComp()
    {
        compClass = typeof(CategoryTradeRequestComp);
    }
}

/// <summary> 
/// 类型化物品交易请求组件。 
/// </summary>
public class CategoryTradeRequestComp : WorldObjectComp
{
    /// <summary>
    /// 存档加载字段前缀。
    /// </summary>
    protected const string loadPrefix = "categoryRQ_";

    /// <summary>
    /// 当前交易请求是否激活。
    /// </summary>
    protected bool active;
    /// <summary>
    /// 请求的物品类别定义。
    /// </summary>
    protected ThingCategoryDef category;
    /// <summary>
    /// 请求的物品总数。
    /// </summary>
    protected int count;
    /// <summary>
    /// 请求剩余未交付的物品数量。
    /// </summary>
    protected int countLeft;
    /// <summary>
    /// 是否接受昆虫肉。
    /// </summary>
    protected bool allowInsectMeat;
    /// <summary>
    /// 是否接受人形肉。
    /// </summary>
    protected bool allowHumanlikeMeat;
    /// <summary>
    /// 请求过期时刻，-1 表示未设置。
    /// </summary>
    protected int expiration = -1;

    /// <summary>
    /// 获取当前是否有活跃的交易请求。
    /// </summary>
    public bool ActiveRequest => active && expiration > Find.TickManager.TicksGame;

    /// <summary>
    /// 初始化类型化物品交易请求。
    /// </summary>
    /// <param name="requestedCategoryDef">请求的物品类别定义。</param>
    /// <param name="requestedCount">请求的物品数量。</param>
    /// <param name="requestedDuration">请求持续的游戏刻数。</param>
    /// <param name="allowInsectMeat">是否接受昆虫肉。</param>
    /// <param name="allowHumanlikeMeat">是否接受人形肉。</param>
    public virtual void InitTradeRequest(ThingCategoryDef requestedCategoryDef, int requestedCount, int requestedDuration, bool allowInsectMeat = false, bool allowHumanlikeMeat = false)
    {
        category = requestedCategoryDef;
        count = requestedCount;
        countLeft = requestedCount;
        this.allowInsectMeat = allowInsectMeat;
        this.allowHumanlikeMeat = allowHumanlikeMeat;
        expiration = Find.TickManager.TicksGame + requestedDuration;
        active = true;
    }

    /// <inheritdoc/>
    public override string CompInspectStringExtra()
    {
        if (ActiveRequest)
        {
            return "OAFrame_CaravanCategoryRequestInfo".Translate(RequestedThingCategoryLabel(category, countLeft, allowInsectMeat, allowHumanlikeMeat).CapitalizeFirst(), (expiration - Find.TickManager.TicksGame).ToStringTicksToDays());
        }
        return null;
    }

    /// <inheritdoc/>
    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        if (ActiveRequest)
        {
            yield return FulfillRequestCommand(caravan);
        }
    }

    /// <summary>
    /// 禁用交易请求。
    /// </summary>
    public void Disable()
    {
        active = false;
        expiration = -1;
        category = null;
        count = 0;
        countLeft = 0;
        allowInsectMeat = false;
        allowHumanlikeMeat = false;
    }

    private Command_Action FulfillRequestCommand(Caravan caravan)
    {
        Command_Action cmmand_Action = new()
        {
            defaultLabel = "CommandFulfillTradeOffer".Translate(),
            defaultDesc = "CommandFulfillTradeOfferDesc".Translate(),
            icon = IconLibrary_OAFrame.TradeCommandIcon,
            action = delegate
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("OAFrame_CommandFulfillCategoryTradeConfirm".Translate(category), delegate
                {
                    Fulfill(caravan);
                }));
            }
        };
        if (!caravan.HasAnyThingOfCategory(category, PlayerCanGive))
        {
            cmmand_Action.Disable("OAFrame_CommandFulfillCategoryTradeFailInsufficient".Translate(RequestedThingCategoryLabel(category, 1, allowInsectMeat, allowHumanlikeMeat)));
        }
        return cmmand_Action;
    }

    private void Fulfill(Caravan caravan)
    {
        List<Thing> list = CaravanInventoryUtility.TakeThings(caravan, delegate (Thing thing)
        {
            if (!thing.def.IsWithinCategory(category))
            {
                return 0;
            }
            if (!PlayerCanGive(thing))
            {
                return 0;
            }
            int num = Mathf.Min(countLeft, thing.stackCount);
            countLeft -= num;
            return num;
        });
        for (int i = 0; i < list.Count; i++)
        {
            list[i].Destroy();
        }
        if (countLeft <= 0)
        {
            QuestUtility.SendQuestTargetSignals(parent.questTags, "CategoryTradeRequestFulfilled", parent.Named("SUBJECT"), caravan.Named("CARAVAN"));
            Disable();
        }
        else
        {
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("OAFrame_FulfillCategoryTradePartComplete".Translate(category, count - countLeft, countLeft), null));
        }
    }

    private bool PlayerCanGive(Thing thing)
    {
        if (thing.def.rotatable && thing.GetRotStage() != RotStage.Fresh)
        {
            return false;
        }

        if (category == ThingCategoryDefOf.MeatRaw)
        {
            if (!thing.def.IsMeat)
            {
                return false;
            }
            MeatSourceCategory meatSource = FoodUtility.GetMeatSourceCategory(thing.def);
            return meatSource switch
            {
                MeatSourceCategory.NotMeat => false,
                MeatSourceCategory.Undefined => true,
                MeatSourceCategory.Insect => allowInsectMeat,
                MeatSourceCategory.Humanlike => allowHumanlikeMeat,
                _ => true,
            };
        }
        return true;
    }

    /// <summary>
    /// 序列化/反序列化此对象需持久保存的字段。
    /// </summary>
    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref active, loadPrefix + nameof(active), defaultValue: false);
        Scribe_Values.Look(ref expiration, loadPrefix + nameof(expiration), 0);
        Scribe_Defs.Look(ref category, loadPrefix + nameof(category));
        Scribe_Values.Look(ref count, loadPrefix + nameof(count), 0);
        Scribe_Values.Look(ref countLeft, loadPrefix + nameof(countLeft), 0);
        Scribe_Values.Look(ref allowInsectMeat, loadPrefix + nameof(allowInsectMeat), defaultValue: false);
        Scribe_Values.Look(ref allowHumanlikeMeat, loadPrefix + nameof(allowHumanlikeMeat), defaultValue: false);
    }

    /// <summary>
    /// 获取请求物品类别的标签文本。
    /// </summary>
    /// <param name="categoryDef">物品类别定义。</param>
    /// <param name="count">物品数量。</param>
    /// <param name="allowInsectMeat">是否允许昆虫肉。</param>
    /// <param name="allowHumanlikeMeat">是否允许人形肉。</param>
    public static string RequestedThingCategoryLabel(ThingCategoryDef categoryDef, int count, bool allowInsectMeat, bool allowHumanlikeMeat)
    {
        string text = "OAFrame_RequestedThingCategoryLabel".Translate(categoryDef.label, count);
        if (categoryDef == ThingCategoryDefOf.MeatRaw)
        {
            if (!allowInsectMeat)
            {
                text += " (" + "OAFrame_NotInsectMeat".Translate() + ")";
            }

            if (!allowHumanlikeMeat)
            {
                text += " (" + "OAFrame_NotHumanlikeMeat".Translate() + ")";
            }
        }
        return text;
    }
}
