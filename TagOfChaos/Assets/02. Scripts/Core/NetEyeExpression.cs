using System.Collections.Generic;
using TagOfChaos.Networking;

// 쿠키 눈 표정 공유 값(Request1202Plan.md 8장 E4·E6·E7, 8.2 "동기화"). 꾸밈 정보라 방장 판정 없이 본인만 쓰고 모두가 읽는다.
// 값 하나(long)에 표정(위 32비트)과 고른 시각(아래 32비트, Net.Clock.Stamp — 밀리초 정수, 넘치면 돌아감)을 묶는다.
// 한 키로 묶어 두 값이 따로 도착해 어긋나는 일이 없다. 늦게 들어온 사람은 시각으로 남은 시간을 계산한다(AgeOf).
// 기본으로 돌아가는 시간 계산(5초)은 쓰는 쪽(플레이어 코드)이 한다 — 여기는 묶기·풀기·읽기·쓰기만.
public static class NetEyeExpression
{
    public const int Default = 0;
    public const int Count = 4; // 0 기본 · 1 화남 · 2 슬픔 · 3 웃음

    public static bool IsValid(int expression) => expression >= 0 && expression < Count;

    public static long Pack(int expression, int at) => ((long)expression << 32) | (uint)at;

    // 알 수 없는 형식·범위 밖 표정이면 false(기본 표정으로 보면 된다)
    public static bool TryUnpack(object raw, out int expression, out int at)
    {
        expression = Default;
        at = 0;
        if (!(raw is long packed)) return false;
        int e = (int)(packed >> 32);
        if (!IsValid(e)) return false;
        expression = e;
        at = unchecked((int)(uint)packed);
        return true;
    }

    // 내 표정을 쓴다(방에 없거나 범위 밖이면 쓰지 않고 false). at은 Net.Clock.Stamp 기준.
    public static bool Write(int expression, int at)
    {
        if (!IsValid(expression) || !Net.Session.InRoom) return false;
        Net.State.SetPlayer(Net.Session.Local, new NetProps { { NetKeys.EyeExpression, Pack(expression, at) } });
        return true;
    }

    public static bool WriteNow(int expression) => Write(expression, Net.Clock.Stamp);

    public static bool TryRead(PlayerId player, out int expression, out int at)
    {
        object raw = null;
        bool found = player.IsValid && Net.State.TryGetPlayer(player, NetKeys.EyeExpression, out raw);
        if (found) return TryUnpack(raw, out expression, out at);
        expression = Default;
        at = 0;
        return false;
    }

    // at이 지금부터 몇 초 전인지(공용 시계 기준, 넘침은 unchecked 차이로 처리). 음수 = 시계 차이로 앞선 값.
    public static float AgeOf(int at) => Net.Clock.AgeOf(at);

    // 순수 계산(시험·임의 시각용): now와 at 모두 Stamp 형식
    public static float AgeSeconds(int now, int at) => unchecked(now - at) / 1000f;

    // Net.State.PlayerChanged 알림에서 이 키가 바뀌었는지
    public static bool Changed(IReadOnlyDictionary<string, object> changed) => changed != null && changed.ContainsKey(NetKeys.EyeExpression);
}
