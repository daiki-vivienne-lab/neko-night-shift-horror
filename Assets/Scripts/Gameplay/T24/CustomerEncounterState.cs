// T24: 新方針の最小試作（見抜く・隠れて魔法・見つかると外）の状態定義。
// シーン側（dots/Codex）はこの型を読んで表示・演出を切り替える。
// 既存ロジック（MonsterAttackState 等）と同じく namespace なし・internal。

/// <summary>来店した客の種類。怪物は人のふりをした客として混ざる。</summary>
internal enum CustomerKind
{
    Normal,
    Monster,
}

/// <summary>
/// 1回の来店（遭遇）の進行段階。
/// Arriving（来店中）→ Observing（観察・魔法が使える）→
/// Repelled（追い払い成功）／ CaughtOutside（発覚して店外へ）→
/// Returning（裏口から復帰中）→ Observing に戻る。Failed は店員を守れなかった終端。
/// </summary>
internal enum EncounterPhase
{
    Arriving,
    Observing,
    Repelled,
    CaughtOutside,
    Returning,
    Failed,
}

/// <summary>魔法を使った結果。発覚（SpottedByClerk）が成功判定より優先される。</summary>
internal enum MagicResult
{
    RepelledMonster,
    WrongTarget,
    SpottedByClerk,
    NotReady,
}

/// <summary>
/// 遭遇1つ分の状態。普通の客と怪物客が同時登場しても、遭遇状態は1つだけ管理する
/// （Kind はその遭遇で追う対象＝怪物客かどうかを表す）。
/// 書き換えは CustomerEncounterLogic だけが行い、シーン側は読むだけ。
/// </summary>
internal sealed class CustomerEncounterState
{
    internal CustomerEncounterState(CustomerKind kind, int experience)
    {
        Kind = kind;
        Phase = EncounterPhase.Arriving;
        Experience = experience;
        JumpScareTriggered = false;
    }

    internal CustomerKind Kind { get; }
    internal EncounterPhase Phase { get; set; }
    internal int Experience { get; set; }
    internal bool JumpScareTriggered { get; set; }
}
