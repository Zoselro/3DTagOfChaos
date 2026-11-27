using System.Collections.Generic;

// 맵 도착 인원 세기(Request1127 5부). 나 = 내 화면의 사실, 다른 사람 = 그 사람이 직접 보낸 도착 알림 → 없으면 공유 상태(LoadedScene).
// Steam·Local에서 LoadedScene은 방장이 처리해야 퍼지는데, 방장이 씬을 불러오는 중이면 보류된다(0/2·0/4로 보였다).
// 화면 표시 전용 — 방장의 진행 판단(RoomLifecycleWatcher)은 방장 사본만 본다.
public interface IArrivalView
{
    IEnumerable<int> Slots { get; }    // 방 안 자리 번호
    int LocalSlot { get; }             // 내 자리 번호
    string LocalSettledScene { get; }  // 내가 다 들어와 알릴 수 있는 씬(아직 로드·보류 중이면 null)
    string HintOf(int slot);           // 그 사람이 직접 알린 씬(없으면 null)
    string LoadedSceneOf(int slot);    // 공유 상태에 적힌 씬(없으면 null)
}

public readonly struct ArrivalCount
{
    public readonly int Arrived;
    public readonly int Total;

    public ArrivalCount(int arrived, int total)
    {
        Arrived = arrived;
        Total = total;
    }

    public bool Everyone => Arrived >= Total;

    public override string ToString() => Arrived + "/" + Total;
}

public static class ArrivalCensus
{
    public static ArrivalCount Count(IArrivalView view, string map)
    {
        int arrived = 0, total = 0;
        if (view == null || string.IsNullOrEmpty(map)) return new ArrivalCount(0, 0);
        int local = view.LocalSlot;
        string mine = view.LocalSettledScene; // 한 번만 읽는다
        foreach (int slot in view.Slots)
        {
            total++;
            if (SceneOf(view, slot, local, mine) == map) arrived++;
        }
        return new ArrivalCount(arrived, total);
    }

    // 가장 최신일 가능성이 높은 것부터: 내 사실 → 직접 알림 → 공유 상태
    private static string SceneOf(IArrivalView view, int slot, int local, string mine)
    {
        if (slot == local && mine != null) return mine;
        return view.HintOf(slot) ?? view.LoadedSceneOf(slot);
    }
}
