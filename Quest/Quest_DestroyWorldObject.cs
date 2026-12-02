using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using System.Collections.Generic;
using Verse;

namespace OberoniaAurea_Frame;

/// <summary> 
/// 任务节点：销毁世界对象。 
/// </summary>
public class QuestNode_DestroyWorldObject : QuestNode
{
    /// <summary>
    /// 输入信号。 
    /// </summary>
    [NoTranslate]
    public SlateRef<string> inSignal;

    /// <summary>
    /// 需要销毁的世界对象（<see cref="WorldObject"/>）集合。 
    /// </summary>
    public SlateRef<IEnumerable<WorldObject>> worldObjects;

    /// <summary>
    /// 是否在清理时销毁。 
    /// </summary>
    public SlateRef<bool> destroyOnCleanup = true;
    /// <summary>
    /// 是否仅在清理时销毁。 
    /// </summary>
    public SlateRef<bool> onlyDestroyOnCleanup = false;

    /// <inheritdoc/>
    protected override bool TestRunInt(Slate slate) => true;

    /// <inheritdoc/>
    protected override void RunInt()
    {
        Slate slate = QuestGen.slate;
        QuestPart_DestroyWorldObject questPart_DestroyWorldObject = new()
        {
            InSignal = QuestGenUtility.HardcodedSignalWithQuestID(inSignal.GetValue(slate)) ?? QuestGen.slate.Get<string>("inSignal"),
            DestroyOnCleanup = destroyOnCleanup.GetValue(slate),
            OnlyDestroyOnCleanup = onlyDestroyOnCleanup.GetValue(slate)
        };
        questPart_DestroyWorldObject.InitWorldObjects(worldObjects.GetValue(slate));
        QuestGen.quest.AddPart(questPart_DestroyWorldObject);
    }
}

/// <summary> 
/// 任务部件：销毁世界对象。 
/// </summary>
public class QuestPart_DestroyWorldObject : QuestPart
{
    /// <summary>
    /// 是否在清理时销毁。 
    /// </summary>
    public bool DestroyOnCleanup = true;
    /// <summary>
    /// 是否仅在清理时销毁。 
    /// </summary>
    public bool OnlyDestroyOnCleanup = false;

    /// <summary>
    /// 输入信号。 
    /// </summary>
    public string InSignal;

    /// <summary>
    /// 需要销毁的世界对象（<see cref="WorldObject"/>）列表。 
    /// </summary>
    public List<WorldObject> worldObjects;

    /// <inheritdoc/>
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref InSignal, nameof(InSignal));
        Scribe_Values.Look(ref DestroyOnCleanup, nameof(DestroyOnCleanup), defaultValue: true);
        Scribe_Values.Look(ref OnlyDestroyOnCleanup, nameof(OnlyDestroyOnCleanup), defaultValue: false);
        Scribe_Collections.Look(ref worldObjects, nameof(worldObjects), LookMode.Reference);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            worldObjects?.RemoveAll(w => w is null);
        }
    }


    /// <inheritdoc/>
    public override void Cleanup()
    {
        base.Cleanup();
        InSignal = null;
        if (DestroyOnCleanup && worldObjects is not null)
        {
            foreach (WorldObject worldObject in worldObjects)
            {
                TryRemove(worldObject);
            }
        }

        worldObjects = null;

        quest?.RemovePart(this);
    }

    /// <inheritdoc/>
    public override IEnumerable<GlobalTargetInfo> QuestLookTargets
    {
        get
        {
            foreach (GlobalTargetInfo questLookTarget in base.QuestLookTargets)
            {
                yield return questLookTarget;
            }

            if (worldObjects is not null)
            {
                foreach (WorldObject worldObject in worldObjects)
                {
                    if (worldObject is not null)
                        yield return worldObject;
                }
            }
        }
    }

    /// <summary>
    /// 初始化世界对象（<see cref="WorldObject"/>）列表。
    /// </summary>
    /// <param name="worldObjects">需要初始化的世界对象集合。</param>
    public void InitWorldObjects(IEnumerable<WorldObject> worldObjects)
    {
        if (worldObjects is null)
        {
            return;
        }

        this.worldObjects ??= [];
        foreach (WorldObject worldObject in worldObjects)
        {
            this.worldObjects.Add(worldObject);
        }
    }

    /// <inheritdoc/>
    public override void Notify_QuestSignalReceived(Signal signal)
    {
        base.Notify_QuestSignalReceived(signal);
        if (worldObjects is null)
        {
            return;
        }
        if (!OnlyDestroyOnCleanup && signal.tag == InSignal)
        {
            foreach (WorldObject worldObject in worldObjects)
            {
                TryRemove(worldObject);
            }
        }
    }

    /// <inheritdoc/>
    public override void AssignDebugData()
    {
        base.AssignDebugData();
        InSignal = "DebugSignal" + Rand.Int;
        if (TileFinder.TryFindNewSiteTile(out PlanetTile tile))
        {
            worldObjects ??= [];
            worldObjects.Add(SiteMaker.MakeSite(
                sitePart: null,
                tile: tile,
                faction: null));
        }
    }

    /// <summary>
    /// 尝试移除世界对象（<see cref="WorldObject"/>）。
    /// </summary>
    /// <param name="worldObject">需要移除的世界对象。</param>
    public static void TryRemove(WorldObject worldObject)
    {
        if (worldObject is not null && worldObject.Spawned)
        {
            if (worldObject is MapParent { HasMap: not false } mapParent)
            {
                mapParent.forceRemoveWorldObjectWhenMapRemoved = true;
            }
            else
            {
                worldObject.Destroy();
            }
        }
    }

}
