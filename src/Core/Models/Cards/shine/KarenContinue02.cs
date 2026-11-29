using ShoujoKagekiAijoKaren.src.Core.Vfx;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using ShoujoKagekiAijoKaren.src.Core.Models.Cards;
using ShoujoKagekiAijoKaren.src.KarenMod.ShineSystem;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ShoujoKagekiAijoKaren.src.Models.Cards;

/// <summary>
/// 永无结束的命运舞台 - 1费12伤，Shine 9，可无限升级
/// 每次升级伤害递增（+4, +5, ...）
/// </summary>
[ShoujoKageki.Core.V1.ShineCard(9)]
public sealed class KarenContinue02 : KarenBaseCardModel
{
    private int _upgradeCount = 0;
    private bool _downgradeToBase;

    public KarenContinue02() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    public override int MaxUpgradeLevel => int.MaxValue;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");

        using var show = new KarenAttackCue(Owner.Creature, cardPlay.Target, KarenAttackStyle.Destiny, potency: (float)DynamicVars.Damage.BaseValue);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromPlayedCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithAttackerFx(show.Start)
            .WithHitVfxNode(show.Hit)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m + CurrentUpgradeLevel);
        _upgradeCount = CurrentUpgradeLevel;
    }

    protected override void AfterDowngraded()
    {
        // 新版已重放剩余等级，只有旧版需要手动恢复。
        if (CardUpgradeCompat.UsesNativePartialDowngrade) return;

        int remaining = _downgradeToBase ? 0 : Math.Max(0, _upgradeCount - 1);
        int shine = this.GetShineValue();
        _upgradeCount = 0;
        for (int i = 0; i < remaining; i++)
        {
            CardUpgradeCompat.UpgradeInternal(this);
            FinalizeUpgradeInternal();
        }
        this.SetShineCurrent(shine);
    }

    // 查看卡牌的“未升级”预览仍需显示基础版，不是一次游戏效果降级。
    internal void DowngradeToBaseForPreview()
    {
        _downgradeToBase = true;
        try
        {
            CardCmd.Downgrade(this);
        }
        finally
        {
            _downgradeToBase = false;
        }
    }
}
