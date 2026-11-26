// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using TagOfChaos.Networking;
using UnityEngine;

// 예전 [PunRPC]·PhotonView.RPC 자리(Request1009Plan.md §115 S4a). 개체 하나(지금은 PhotonView 번호, S4c에서 NetObjectId)에
// "동작 번호 + 인자들"을 감싸는 층(Net)으로 보낸다 — Photon이든 Steam이든 같은 코드다.
// - All: PUN처럼 나에게는 바로(같은 호출 안에서) 실행하고 남에게 보낸다. 바로 실행에 기대는 코드가 있다(HideOrSeekPlayer 잡기 거절 등).
// - Others: 남에게만. ToPlayer: 그 사람에게만(나라면 바로 실행).
// 받는 쪽은 INetRpcTarget.OnNetRpc(동작 번호, 인자, 보낸 사람 정보)로 받는다. 보낸 사람은 전송 계층이 확인한 번호다(위조 불가).
public readonly struct NetRpcInfo
{
    // PhotonMessageInfo와 같은 이름의 칸 — 받는 메서드 본문을 그대로 쓰기 위해(소유자 비교가 아직 Photon Player라 S5에서 정리)
    public readonly NetPlayer Sender;
    public readonly int SenderSlot;
    public readonly double SentServerTime;
    public readonly bool FromHost;

    public NetRpcInfo(NetPlayer sender, int senderSlot, double sentServerTime, bool fromHost)
    {
        Sender = sender;
        SenderSlot = senderSlot;
        SentServerTime = sentServerTime;
        FromHost = fromHost;
    }
}

public interface INetRpcTarget
{
    void OnNetRpc(byte op, object[] args, in NetRpcInfo info);
}

public static class NetRpc
{
    private static NetEventListener listener;

    public static int Received { get; private set; }   // 시험·로그용
    public static int Dropped { get; private set; }

    public static void ToAll(int objectId, byte op, params object[] args)
    {
        Invoke(objectId, op, args, LocalInfo());                 // 나: 바로
        Send(NetTarget.Others, objectId, op, args);
    }

    public static void ToOthers(int objectId, byte op, params object[] args) => Send(NetTarget.Others, objectId, op, args);

    public static void ToPlayer(NetPlayer target, int objectId, byte op, params object[] args)
    {
        if (target == null) return;
        if (target.IsLocal)
        {
            Invoke(objectId, op, args, LocalInfo());
            return;
        }
        PlayerId id = Net.Session.FromSlot(target.ActorNumber);
        if (id.IsValid) Send(NetTarget.Only(id), objectId, op, args);
    }

    private static void Send(NetTarget to, int objectId, byte op, object[] args)
    {
        EnsureListening();
        NetEvents.Send(NetEventCodes.EntityRpc, new object[] { objectId, op, Net.Clock.Time, args ?? new object[0] }, to);
    }

    private static NetRpcInfo LocalInfo() =>
        new NetRpcInfo(NetPlayer.Local, Net.Session.LocalSlot(), Net.Clock.Time, Net.Session.IsHost);

    // 받기: 처음 쓰일 때(보내기·개체 등록) 켜고, Play 동안 켜 둔다
    public static void EnsureListening()
    {
        if (listener == null) listener = new NetEventListener(OnEvent, NetEventCodes.EntityRpc);
        listener.Enable();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ListenOnPlay() => EnsureListening();

    private static void OnEvent(NetEvent e)
    {
        if (!(e.Data is object[] d) || d.Length < 4 || !(d[0] is int objectId) || !(d[1] is byte op) || !(d[2] is double sentAt) || !(d[3] is object[] args))
        {
            Dropped++;
            return;
        }
        Invoke(objectId, op, args, new NetRpcInfo(RoomState.PlayerOf(Net.Session.FromSlot(e.Sender)), e.Sender, sentAt, e.FromHost));
    }

    private static void Invoke(int objectId, byte op, object[] args, in NetRpcInfo info)
    {
        NetEntity view = NetEntity.Find(objectId); // S4c에서 감싸는 층 개체 목록으로 바꾼다
        INetRpcTarget target = view != null ? view.GetComponent<INetRpcTarget>() : null;
        if (target == null)
        {
            Dropped++;
            Debug.LogWarning($"[NetRpc] No target for object {objectId} (op {op}) — dropped.");
            return;
        }
        try
        {
            target.OnNetRpc(op, args, info);
            Received++;
        }
        catch (System.InvalidCastException)
        {
            Dropped++;
            Debug.LogWarning($"[NetRpc] Bad arguments for object {objectId} op {op} from actor {info.SenderSlot} — dropped.");
        }
        catch (System.IndexOutOfRangeException)
        {
            Dropped++;
            Debug.LogWarning($"[NetRpc] Missing arguments for object {objectId} op {op} from actor {info.SenderSlot} — dropped.");
        }
    }
}
