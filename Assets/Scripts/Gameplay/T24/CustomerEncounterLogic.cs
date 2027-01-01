// T24: 新方針の最小試作（見抜く・隠れて魔法・見つかると外）のロジック。
// 入力・視界判定・表示・演出はシーン側（dots/Codex）が担い、
// ここは「対象が怪物か」「店員から見えているか」を受け取って結果と状態遷移だけを返す。

internal sealed class CustomerEncounterLogic
{
    /// <summary>怪物を追い払えたときに得る経験値。</summary>
    internal const int ExperiencePerRepel = 10;

    /// <summary>
    /// 現在の遭遇状態。StartEncounter 前は null。
    /// シーン側はこれを読んで表示・操作可否を切り替える。
    /// </summary>
    internal CustomerEncounterState State { get; private set; }

    /// <summary>
    /// 新しい来店（遭遇）を始める。Phase は Arriving から。
    /// 経験値は猫側の蓄積として前回の遭遇から引き継ぐ。
    /// </summary>
    internal CustomerEncounterState StartEncounter(CustomerKind kind)
    {
        int experience = State != null ? State.Experience : 0;
        State = new CustomerEncounterState(kind, experience);
        return State;
    }

    /// <summary>
    /// 客が店内に入り切り、観察できる状態になったらシーン側が呼ぶ。
    /// Arriving → Observing の遷移はこのメソッドだけ。遷移できたら true。
    /// </summary>
    internal bool BeginObserving()
    {
        if (State == null || State.Phase != EncounterPhase.Arriving)
            return false;

        State.Phase = EncounterPhase.Observing;
        return true;
    }

    /// <summary>
    /// 魔法を使う。targetIsMonster は狙った客が怪物か、seenByClerk は
    /// 魔法の瞬間に店員から見えているか（遮蔽物込みの視界判定はシーン側）。
    /// 発覚が最優先：見られていたら成功判定を成立させず、店外へ出される。
    /// </summary>
    internal MagicResult TryUseMagic(bool targetIsMonster, bool seenByClerk)
    {
        if (State == null || State.Phase != EncounterPhase.Observing)
            return MagicResult.NotReady;

        if (seenByClerk)
        {
            State.Phase = EncounterPhase.CaughtOutside;
            return MagicResult.SpottedByClerk;
        }

        if (!targetIsMonster || State.Kind != CustomerKind.Monster)
            return MagicResult.WrongTarget;

        State.Phase = EncounterPhase.Repelled;
        State.Experience += ExperiencePerRepel;
        return MagicResult.RepelledMonster;
    }

    /// <summary>店外に出された猫が裏口へ向かい始めたら呼ぶ。CaughtOutside → Returning。</summary>
    internal bool BeginReturn()
    {
        if (State == null || State.Phase != EncounterPhase.CaughtOutside)
            return false;

        State.Phase = EncounterPhase.Returning;
        return true;
    }

    /// <summary>裏口から店内に戻れたら呼ぶ。Returning → Observing（再挑戦できる）。</summary>
    internal bool CompleteReturn()
    {
        if (State == null || State.Phase != EncounterPhase.Returning)
            return false;

        State.Phase = EncounterPhase.Observing;
        return true;
    }

    /// <summary>
    /// 怪物が店員に到達するなど、守れなかったときにシーン側が呼ぶ。
    /// 終端状態（Repelled / Failed）からは遷移しない。遷移できたら true。
    /// </summary>
    internal bool MarkFailed()
    {
        if (State == null ||
            State.Phase == EncounterPhase.Repelled ||
            State.Phase == EncounterPhase.Failed)
            return false;

        State.Phase = EncounterPhase.Failed;
        return true;
    }

    /// <summary>
    /// ジャンプスケア（棚の陰で怪物客が急に振り返る）の発火判定。
    /// nearMonsterBehindShelf はシーン側の近接判定。1回の遭遇で初回だけ true を返し、
    /// 連発しない。怪物でない・観察中でないときは発火しない。
    /// </summary>
    internal bool TryTriggerJumpScare(bool nearMonsterBehindShelf)
    {
        if (!nearMonsterBehindShelf || State == null ||
            State.Kind != CustomerKind.Monster ||
            State.Phase != EncounterPhase.Observing ||
            State.JumpScareTriggered)
            return false;

        State.JumpScareTriggered = true;
        return true;
    }
}
