// T25: 1夜の流れの状態定義。シーン側（dots/Codex）はこの型を読んで
// 客・店員・警戒ゲージ・排出演出を切り替える。namespace なし・internal（既存規約）。

using System;
using System.Collections.Generic;

/// <summary>店員の作業。位置・向き・モーションはシーン側、状態と切替はロジック側。</summary>
internal enum ClerkActivity
{
    AtRegister,
    Stocking,
    TidyingShelf,
    Cleaning,
    InBackRoom,
}

/// <summary>客の買い物段階。怪物も真似るが、違和感（棚が減らない等）が出る。</summary>
internal enum ShoppingStage
{
    Entering,
    BrowsingShelf,
    TakingItem,
    AtRegister,
    Leaving,
    Done,
    Repelled,
}

/// <summary>
/// 怪物の違和感セット。普通の客は None。シーン側はこれを見て
/// 影・足音・匂い・棚の減り・足跡の描画／音を切り替える。
/// </summary>
[Flags]
internal enum CustomerTell
{
    None = 0,
    WrongShadow = 1 << 0,
    NoFootsteps = 1 << 1,
    NoSmell = 1 << 2,
    ShelfNotDecreasing = 1 << 3,
    FootprintsOnly = 1 << 4,
}

/// <summary>
/// 魔法の瞬間に店員がどう気づいたか。判定入力（視界・遮蔽・照明のちらつき等）はシーン側。
/// None は「見ていない場所・タイミング」で、警戒ゲージ増加ゼロが最優先ルール。
/// </summary>
internal enum ClerkPerception
{
    None,
    Indirect,
    Direct,
}

/// <summary>猫が店外へ出される理由。演出を分けるため区別して返す。</summary>
internal enum EjectionReason
{
    None,
    AngryCustomer,
    ClerkGaugeFull,
}

/// <summary>猫の居場所。排出中は魔法で守れない。</summary>
internal enum CatLocation
{
    Inside,
    EjectedOutside,
    Returning,
}

/// <summary>1夜の進行。Cleared は朝到達、Failed は怪物が店員に到達。</summary>
internal enum NightPhase
{
    Running,
    Cleared,
    Failed,
}

/// <summary>魔法を使った結果の種別。</summary>
internal enum NightMagicResult
{
    RepelledMonster,
    WrongTargetEjected,
    GaugeFullEjected,
    NotReady,
}

/// <summary>
/// 魔法1回分の結果。GaugeDelta と Perception は「なんだ？」の反応と
/// ゲージ表示に使う。EjectionReason が None 以外なら抱えて運ぶ演出へ。
/// </summary>
internal readonly struct NightMagicOutcome
{
    internal NightMagicOutcome(
        NightMagicResult result,
        ClerkPerception perception,
        float gaugeDelta,
        EjectionReason ejectionReason)
    {
        Result = result;
        Perception = perception;
        GaugeDelta = gaugeDelta;
        EjectionReason = ejectionReason;
    }

    internal NightMagicResult Result { get; }
    internal ClerkPerception Perception { get; }
    internal float GaugeDelta { get; }
    internal EjectionReason EjectionReason { get; }
}

/// <summary>
/// 客1人分の状態。書き換えは NightFlowLogic だけが行い、シーン側は読むだけ。
/// </summary>
internal sealed class NightCustomerState
{
    internal NightCustomerState(int id, CustomerKind kind, CustomerTell tells)
    {
        Id = id;
        Kind = kind;
        Tells = tells;
        Stage = ShoppingStage.Entering;
        JumpScareTriggered = false;
    }

    internal int Id { get; }
    internal CustomerKind Kind { get; }
    internal CustomerTell Tells { get; }
    internal ShoppingStage Stage { get; set; }
    internal bool JumpScareTriggered { get; set; }

    /// <summary>店内にいて、まだ退店・追い払いされていないか。</summary>
    internal bool IsActive =>
        Stage != ShoppingStage.Done && Stage != ShoppingStage.Repelled;

    /// <summary>
    /// 商品を取ったときに棚が減るか。怪物は真似るだけで棚が減らない
    /// （ShelfNotDecreasing の違和感）。シーン側は棚の見た目にこれを使う。
    /// </summary>
    internal bool ShelfItemDecreases => Kind == CustomerKind.Normal;
}

/// <summary>
/// 1夜分の状態。書き換えは NightFlowLogic だけが行い、シーン側は読むだけ。
/// </summary>
internal sealed class NightFlowState
{
    private readonly List<NightCustomerState> customers = new List<NightCustomerState>();

    internal NightPhase Phase { get; set; } = NightPhase.Running;
    internal CatLocation CatLocation { get; set; } = CatLocation.Inside;
    internal EjectionReason LastEjectionReason { get; set; } = EjectionReason.None;

    /// <summary>警戒ゲージ 0〜100。満タンで店員に捕まり店外へ。</summary>
    internal float AlertGauge { get; set; }

    internal int Experience { get; set; }
    internal float ElapsedSeconds { get; set; }
    internal float NightDurationSeconds { get; set; }

    /// <summary>これまでに来店した客（退店・追い払い済みを含む）。</summary>
    internal IReadOnlyList<NightCustomerState> Customers => customers;

    /// <summary>まだ来店していない客の数。</summary>
    internal int WaitingCustomerCount { get; set; }

    internal void AddCustomer(NightCustomerState customer) => customers.Add(customer);

    internal NightCustomerState FindCustomer(int customerId)
    {
        for (int i = 0; i < customers.Count; i++)
        {
            if (customers[i].Id == customerId)
                return customers[i];
        }
        return null;
    }

    /// <summary>レジ待ちの客がいるか。店員のレジ優先判定に使う。</summary>
    internal bool HasCustomerAtRegister
    {
        get
        {
            for (int i = 0; i < customers.Count; i++)
            {
                if (customers[i].Stage == ShoppingStage.AtRegister)
                    return true;
            }
            return false;
        }
    }
}
