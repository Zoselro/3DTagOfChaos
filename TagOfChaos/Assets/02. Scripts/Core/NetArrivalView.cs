using System.Collections.Generic;
using TagOfChaos.Networking;

// 도착 세기가 보는 실제 세상(Request1127 5부) — 감싸는 층(Net.Session·Net.State)과 도착 알림만 쓴다. Photon·Steam·Local 공통.
public sealed class NetArrivalView : IArrivalView
{
    public static readonly NetArrivalView Instance = new NetArrivalView();

    private NetArrivalView() { }

    public IEnumerable<int> Slots => NetPlayer.Slots;
    public int LocalSlot => Net.Session.LocalSlot();
    public string LocalSettledScene => RoomSceneFollower.LocalSettledScene();

    public string HintOf(int slot) =>
        ArrivalHintService.Hints.TryGet(Net.Session.FromSlot(slot), out string scene) ? scene : null;

    public string LoadedSceneOf(int slot) =>
        Net.State.TryGetPlayer(Net.Session.FromSlot(slot), NetKeys.LoadedScene, out object v) ? v as string : null;
}
