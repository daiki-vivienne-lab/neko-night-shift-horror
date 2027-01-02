// T25: 店員の作業状態の切替ロジック。
// レジ待ちの客がいる間はレジ優先、それ以外は空き作業からランダム選択。
// 乱数はシード注入で、テストでは同じ順序を再現できる。
// 移動・向き・作業モーションはシーン側が CurrentActivity を読んで行う。

using System;

internal sealed class ClerkActivityLogic
{
    // 空き作業の候補（レジ以外）。裏にいる間は魔法を見られない時間になる。
    private static readonly ClerkActivity[] IdleActivities =
    {
        ClerkActivity.Stocking,
        ClerkActivity.TidyingShelf,
        ClerkActivity.Cleaning,
        ClerkActivity.InBackRoom,
    };

    private readonly Random random;

    internal ClerkActivityLogic(int seed)
    {
        random = new Random(seed);
        CurrentActivity = ClerkActivity.AtRegister;
        RemainingSeconds = DurationFor(CurrentActivity);
    }

    internal ClerkActivity CurrentActivity { get; private set; }

    /// <summary>現在の作業の残り時間（秒）。シーン側の観察表示に使ってよい。</summary>
    internal float RemainingSeconds { get; private set; }

    /// <summary>
    /// 時間を進める。作業が切り替わったら true を返す。
    /// customerWaitingAtRegister が true の間は、作業時間に関係なくレジへ戻る。
    /// </summary>
    internal bool Update(float deltaSeconds, bool customerWaitingAtRegister)
    {
        if (customerWaitingAtRegister)
        {
            if (CurrentActivity == ClerkActivity.AtRegister)
                return false;

            SwitchTo(ClerkActivity.AtRegister);
            return true;
        }

        RemainingSeconds -= deltaSeconds;
        if (RemainingSeconds > 0f)
            return false;

        SwitchTo(ChooseNextActivity());
        return true;
    }

    /// <summary>次の空き作業をランダムに選ぶ。同じ作業の連続は避ける。</summary>
    internal ClerkActivity ChooseNextActivity()
    {
        ClerkActivity next;
        do
        {
            next = IdleActivities[random.Next(IdleActivities.Length)];
        }
        while (next == CurrentActivity);

        return next;
    }

    private void SwitchTo(ClerkActivity activity)
    {
        CurrentActivity = activity;
        RemainingSeconds = DurationFor(activity);
    }

    /// <summary>作業ごとの滞在時間（秒）の範囲から1つ引く。暫定値、試遊で調整する。</summary>
    private float DurationFor(ClerkActivity activity)
    {
        switch (activity)
        {
            case ClerkActivity.AtRegister:
                return Range(6f, 10f);
            case ClerkActivity.Stocking:
                return Range(8f, 14f);
            case ClerkActivity.TidyingShelf:
                return Range(6f, 12f);
            case ClerkActivity.Cleaning:
                return Range(6f, 10f);
            case ClerkActivity.InBackRoom:
                return Range(5f, 9f);
            default:
                return Range(6f, 10f);
        }
    }

    private float Range(float min, float max)
    {
        return min + (float)random.NextDouble() * (max - min);
    }
}
