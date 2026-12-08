using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ShoujoKagekiAijoKaren.src.Core.Models.Cards.globalMove;

/// <summary>
/// 下一个舞台 - 在牌堆之间移动时抽牌
/// </summary>
public sealed class KarenNextStage : KarenBaseCardModel
{
    public KarenNextStage() : base(3, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    protected override HashSet<CardTag> CanonicalTags => [KarenCustomEnum.PromisePileRelated];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 无打出效果
    }

    public override async Task OnAddedToPromisePile()
    {
        if (!IsUpgraded)
        {
            await TriggerEffect(new BlockingPlayerChoiceContext());
        }
    }

    override public async Task OnRemovedFromPromisePile()
    {
        if (!IsUpgraded)
        {
            await TriggerEffect(new BlockingPlayerChoiceContext());
        }
    }


    public override Task OnGlobalMove(PileType from, PileType to, AbstractModel? source)
    {
        if (!IsUpgraded || Owner.Creature.CombatState is not { } combat || CombatManager.Instance.IsOverOrEnding)
            return Task.CompletedTask;

        var run = RunManager.Instance;
        var queue = run.ActionQueueSynchronizer;
        var action = queue.GenerateHookAction(Owner.NetId, GameActionType.CombatPlayPhaseOnly);
        var context = new HookPlayerChoiceContext(Owner, run.NetService.NetId, action.ActionType);
        _ = context.AssignTaskAndWaitForPauseOrCompletion(DrawWhenStarted(action, Owner, combat, DynamicVars.Cards.IntValue));
        action.SetChoiceContext(context);
        if (LocalContext.IsMe(Owner))
            queue.RequestEnqueueHookAction(action);
        return Task.CompletedTask;
    }

    private static async Task DrawWhenStarted(GenericHookGameAction action, Player owner, ICombatState combat, int count)
    {
        await action.ExecutionStartedTask;
        // An idle executor can start the new action synchronously while the movement hook is still returning.
        await Task.Yield();
        if (ReferenceEquals(owner.Creature.CombatState, combat) && !owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.Draw(new GameActionPlayerChoiceContext(action), count, owner);
    }

    public async Task TriggerEffect(PlayerChoiceContext ctx)
    {
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, Owner);
    }
}
