// T25: 1夜の流れのロジック。来店順・客の種類と違和感・買い物段階・
// 警戒ゲージ・誤射即時排出・店員の作業・朝到達／失敗・経験値を管理する。
// 入力・視界判定・移動・表示・演出はシーン側（dots/Codex）が担い、
// ここは知覚入力（ClerkPerception）と魔法の目立ち度を受け取って結果を返す。

using System;
using System.Collections.Generic;

internal sealed class NightFlowLogic
{
    /// <summary>怪物を追い払えたときに得る経験値（T24 と同じ暫定値）。</summary>
    internal const int ExperiencePerRepel = 10;

    /// <summary>警戒ゲージの上限。満タンで店員に捕まり店外へ。</summary>
    internal const float AlertGaugeMax = 100f;

    /// <summary>直接知覚（視界内に猫／魔法が見える）のゲージ増加。暫定値。</summary>
    internal const float DirectPerceptionGaugeGain = 40f;

    /// <summary>間接知覚の基礎増加。目立ち度 0 のときの値。暫定値。</summary>
    internal const float IndirectPerceptionBaseGain = 10f;

    /// <summary>間接知覚で目立ち度 1 のときに上乗せされる増加。暫定値。</summary>
    internal const float IndirectPerceptionConspicuousGain = 30f;

    /// <summary>警戒ゲージが時間経過で減る速度（/秒）。暫定値。</summary>
    internal const float AlertGaugeDecayPerSecond = 2f;

    // 怪物に割り当てる違和感セットの巡回。影だけに頼らず複数要素で見分けさせる。
    private static readonly CustomerTell[] MonsterTellSets =
    {
        CustomerTell.WrongShadow | CustomerTell.NoFootsteps,
        CustomerTell.NoSmell | CustomerTell.ShelfNotDecreasing,
        CustomerTell.FootprintsOnly | CustomerTell.WrongShadow,
        CustomerTell.NoFootsteps | CustomerTell.ShelfNotDecreasing,
        CustomerTell.NoSmell | CustomerTell.FootprintsOnly,
    };

    private readonly Queue<CustomerKind> waitingCustomers = new Queue<CustomerKind>();
    private int nextCustomerId;
    private int monsterCount;

    internal NightFlowLogic(int seed, float nightDurationSeconds)
    {
        State = new NightFlowState { NightDurationSeconds = nightDurationSeconds };
        ClerkActivity = new ClerkActivityLogic(seed);
    }

    internal NightFlowState State { get; }

    /// <summary>店員の作業状態。シーン側はこれを読んで移動・向きを決める。</summary>
    internal ClerkActivityLogic ClerkActivity { get; }

    /// <summary>
    /// 今夜の来店順を登録する。客の種類はシーン側／演出側が決めて渡す。
    /// 実際の来店は SpawnNextCustomer で1人ずつ起こす。
    /// </summary>
    internal void EnqueueCustomers(IEnumerable<CustomerKind> kinds)
    {
        foreach (CustomerKind kind in kinds)
            waitingCustomers.Enqueue(kind);

        State.WaitingCustomerCount = waitingCustomers.Count;
    }

    /// <summary>
    /// 次の客を来店させる。怪物には違和感セットを割り当てる。
    /// 来店待ちがいなければ null。
    /// </summary>
    internal NightCustomerState SpawnNextCustomer()
    {
        if (waitingCustomers.Count == 0 || State.Phase != NightPhase.Running)
            return null;

        CustomerKind kind = waitingCustomers.Dequeue();
        State.WaitingCustomerCount = waitingCustomers.Count;

        CustomerTell tells = CustomerTell.None;
        if (kind == CustomerKind.Monster)
        {
            tells = MonsterTellSets[monsterCount % MonsterTellSets.Length];
            monsterCount++;
        }

        var customer = new NightCustomerState(nextCustomerId++, kind, tells);
        State.AddCustomer(customer);
        return customer;
    }

    /// <summary>
    /// 客の買い物段階を1つ進める（来店→棚を見る→商品を取る→レジ→退店→完了）。
    /// 移動や滞在時間はシーン側が持ち、段階が進むタイミングで呼ぶ。
    /// 進められたら true。
    /// </summary>
    internal bool AdvanceShoppingStage(int customerId)
    {
        NightCustomerState customer = State.FindCustomer(customerId);
        if (customer == null || !customer.IsActive)
            return false;

        switch (customer.Stage)
        {
            case ShoppingStage.Entering:
                customer.Stage = ShoppingStage.BrowsingShelf;
                return true;
            case ShoppingStage.BrowsingShelf:
                customer.Stage = ShoppingStage.TakingItem;
                return true;
            case ShoppingStage.TakingItem:
                customer.Stage = ShoppingStage.AtRegister;
                return true;
            case ShoppingStage.AtRegister:
                customer.Stage = ShoppingStage.Leaving;
                return true;
            case ShoppingStage.Leaving:
                customer.Stage = ShoppingStage.Done;
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// 魔法を使う。perception は店員の知覚（None ならゲージ増加ゼロが最優先）、
    /// conspicuousness は魔法の目立ち度 0〜1（電気系の派手な魔法ほど大きい）。
    /// 普通の客への誤射はゲージと無関係に即時排出（怒った客が連れていく）。
    /// ゲージが満タンになった場合は追い払いを成立させず、店員に捕まって排出される。
    /// </summary>
    internal NightMagicOutcome TryUseMagic(
        int customerId,
        ClerkPerception perception,
        float conspicuousness)
    {
        NightCustomerState customer = State.FindCustomer(customerId);
        if (State.Phase != NightPhase.Running ||
            State.CatLocation != CatLocation.Inside ||
            customer == null ||
            !customer.IsActive)
        {
            return new NightMagicOutcome(
                NightMagicResult.NotReady, perception, 0f, EjectionReason.None);
        }

        float gaugeDelta = GaugeGainFor(perception, conspicuousness);

        if (customer.Kind == CustomerKind.Normal)
        {
            ApplyGauge(gaugeDelta);
            Eject(EjectionReason.AngryCustomer);
            return new NightMagicOutcome(
                NightMagicResult.WrongTargetEjected,
                perception,
                gaugeDelta,
                EjectionReason.AngryCustomer);
        }

        ApplyGauge(gaugeDelta);
        if (State.AlertGauge >= AlertGaugeMax)
        {
            Eject(EjectionReason.ClerkGaugeFull);
            return new NightMagicOutcome(
                NightMagicResult.GaugeFullEjected,
                perception,
                gaugeDelta,
                EjectionReason.ClerkGaugeFull);
        }

        customer.Stage = ShoppingStage.Repelled;
        State.Experience += ExperiencePerRepel;
        return new NightMagicOutcome(
            NightMagicResult.RepelledMonster, perception, gaugeDelta, EjectionReason.None);
    }

    /// <summary>
    /// 時間を進める。警戒ゲージの減少、店員の作業切替、朝到達の判定を行う。
    /// 店員の作業が切り替わったら true を返す。
    /// </summary>
    internal bool Tick(float deltaSeconds)
    {
        if (State.Phase != NightPhase.Running || deltaSeconds <= 0f)
            return false;

        State.ElapsedSeconds += deltaSeconds;
        if (State.ElapsedSeconds >= State.NightDurationSeconds)
        {
            State.Phase = NightPhase.Cleared;
            return false;
        }

        State.AlertGauge = Math.Max(
            0f, State.AlertGauge - AlertGaugeDecayPerSecond * deltaSeconds);

        return ClerkActivity.Update(deltaSeconds, State.HasCustomerAtRegister);
    }

    /// <summary>店外に出された猫が裏口へ向かい始めたら呼ぶ。</summary>
    internal bool BeginReturn()
    {
        if (State.CatLocation != CatLocation.EjectedOutside)
            return false;

        State.CatLocation = CatLocation.Returning;
        return true;
    }

    /// <summary>裏口から店内に戻れたら呼ぶ。再び魔法で守れる。</summary>
    internal bool CompleteReturn()
    {
        if (State.CatLocation != CatLocation.Returning)
            return false;

        State.CatLocation = CatLocation.Inside;
        return true;
    }

    /// <summary>
    /// 怪物が店員に到達したらシーン側が呼ぶ。排出中でも怪物は近づき続けるため、
    /// 猫の居場所に関係なく失敗になる。遷移できたら true。
    /// </summary>
    internal bool MarkMonsterReachedClerk(int customerId)
    {
        NightCustomerState customer = State.FindCustomer(customerId);
        if (State.Phase != NightPhase.Running ||
            customer == null ||
            customer.Kind != CustomerKind.Monster ||
            !customer.IsActive)
        {
            return false;
        }

        State.Phase = NightPhase.Failed;
        return true;
    }

    /// <summary>
    /// ジャンプスケア（棚の陰で怪物客が急に振り返る）の発火判定。
    /// 客ごとに初回だけ true を返し、連発しない。
    /// </summary>
    internal bool TryTriggerJumpScare(int customerId, bool nearMonsterBehindShelf)
    {
        NightCustomerState customer = State.FindCustomer(customerId);
        if (!nearMonsterBehindShelf ||
            State.Phase != NightPhase.Running ||
            customer == null ||
            customer.Kind != CustomerKind.Monster ||
            !customer.IsActive ||
            customer.JumpScareTriggered)
        {
            return false;
        }

        customer.JumpScareTriggered = true;
        return true;
    }

    private static float GaugeGainFor(ClerkPerception perception, float conspicuousness)
    {
        switch (perception)
        {
            case ClerkPerception.Direct:
                return DirectPerceptionGaugeGain;
            case ClerkPerception.Indirect:
                float clamped = Math.Max(0f, Math.Min(1f, conspicuousness));
                return IndirectPerceptionBaseGain +
                       IndirectPerceptionConspicuousGain * clamped;
            default:
                // 見ていない場所・タイミングでは増加ゼロ（最優先ルール）。
                return 0f;
        }
    }

    private void ApplyGauge(float delta)
    {
        State.AlertGauge = Math.Min(AlertGaugeMax, State.AlertGauge + delta);
    }

    private void Eject(EjectionReason reason)
    {
        State.CatLocation = CatLocation.EjectedOutside;
        State.LastEjectionReason = reason;
        // 排出後はゲージを 0 に戻す（戻ってきた直後に即満タンにならない）。
        State.AlertGauge = 0f;
    }
}
