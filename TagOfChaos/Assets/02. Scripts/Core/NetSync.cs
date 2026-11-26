using System.Collections.Generic;
using TagOfChaos.Networking;
using UnityEngine;

// 예전 OnPhotonSerializeView(PhotonView가 초당 N번 부르던 위치·상태 동기화) 자리(Request1009Plan.md §115 S4b).
// 개체는 INetSyncTarget을 구현해 켜질 때 NetSync.Register, 꺼질 때 Unregister만 한다. 주기·묶음·전송은 NetSyncLoop가 맡는다
// — Photon이든 Steam이든 같은 코드(감싸는 층 Net, 믿을 수 없는 통로 Unreliable).
public interface INetSyncTarget
{
    int SyncId { get; }          // 개체 번호(지금은 PhotonView 번호, S4c에서 NetObjectId)
    bool SyncOwned { get; }      // 내가 쓰는 쪽(주인)인가
    int SyncOwnerSlot { get; }   // 주인 번호 — 이 사람이 보낸 것만 받는다(위치 위조 막기)
    void WriteSync(NetWriter writer);
    void ReadSync(NetReader reader, double sentAt);
}

// 묶음 형식과 바뀐 것만 보내기(순수 로직 — Unity 루프 없이 시험한다).
// 패킷 = [보낸 시각 double][칸 수 ushort] + 칸마다 [개체 번호 int][길이 ushort][내용].
// 길이가 있어 받는 쪽이 모르는 개체(아직 생성 전)·남의 위조 칸을 건너뛸 수 있다.
// PhotonView의 UnreliableOnChange처럼 내용이 그대로면 보내지 않고, 대신 KeepAliveSeconds마다 한 번은 보낸다(늦게 들어온 사람·잃은 패킷).
public sealed class NetSyncBatch
{
    public const double KeepAliveSeconds = 1.0;

    private readonly List<INetSyncTarget> targets = new List<INetSyncTarget>();
    private readonly Dictionary<int, uint> lastHash = new Dictionary<int, uint>();
    private readonly Dictionary<int, double> lastSentAt = new Dictionary<int, double>();
    private readonly NetWriter entry = new NetWriter(128);
    private readonly NetWriter body = new NetWriter(512);

    public int Count => targets.Count;
    public int Applied { get; private set; }     // 시험·로그용
    public int Skipped { get; private set; }
    public int Rejected { get; private set; }
    public int Malformed { get; private set; }

    public void Add(INetSyncTarget target)
    {
        if (target != null && !targets.Contains(target)) targets.Add(target);
    }

    public void Remove(INetSyncTarget target)
    {
        if (target == null || !targets.Remove(target)) return;
        lastHash.Remove(target.SyncId);
        lastSentAt.Remove(target.SyncId);
    }

    public void Clear()
    {
        targets.Clear();
        lastHash.Clear();
        lastSentAt.Clear();
    }

    // 내 개체 중 바뀌었거나 오래된 것만 패킷에 쓴다. 쓴 칸 수를 돌려준다(0이면 보낼 것 없음).
    public int Write(NetWriter packet, double now)
    {
        body.Reset();
        int count = 0;
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            INetSyncTarget t = targets[i];
            if (t is Object unityObject && unityObject == null) { targets.RemoveAt(i); continue; } // 꺼짐 없이 사라진 개체
            if (!t.SyncOwned) continue;
            entry.Reset();
            t.WriteSync(entry);
            if (entry.Length > ushort.MaxValue) { Debug.LogWarning($"[NetSync] Entry {t.SyncId} too large ({entry.Length} bytes) — skipped."); continue; }

            int id = t.SyncId;
            uint hash = BlobPatch.Hash(entry.Buffer, entry.Length);
            bool same = lastHash.TryGetValue(id, out uint previous) && previous == hash;
            if (same && lastSentAt.TryGetValue(id, out double sentAt) && now - sentAt < KeepAliveSeconds) continue;
            lastHash[id] = hash;
            lastSentAt[id] = now;

            body.WriteInt(id);
            body.WriteUShort((ushort)entry.Length);
            body.WriteBytes(entry.Buffer, 0, entry.Length);
            count++;
        }
        packet.Reset();
        if (count == 0) return 0;
        packet.WriteDouble(now);
        packet.WriteUShort((ushort)count);
        packet.WriteBytes(body.Buffer, 0, body.Length);
        return count;
    }

    // 받은 패킷을 풀어 남의 개체에 넣는다. 형식이 깨지면 그 뒤는 버린다(예외를 밖으로 내지 않음).
    public void Read(NetReader packet, int fromSlot)
    {
        try
        {
            double sentAt = packet.ReadDouble();
            int count = packet.ReadUShort();
            for (int i = 0; i < count; i++)
            {
                int id = packet.ReadInt();
                int length = packet.ReadUShort();
                if (length > packet.Remaining) throw new NetReadException("NetSync: entry longer than packet");
                INetSyncTarget t = Find(id);
                if (t == null || t.SyncOwned) { packet.Skip(length); Skipped++; continue; }
                if (t.SyncOwnerSlot != fromSlot) { packet.Skip(length); Rejected++; continue; }

                int start = packet.Position;
                t.ReadSync(packet, sentAt);
                int used = packet.Position - start;
                if (used > length) throw new NetReadException("NetSync: entry " + id + " read " + used + " of " + length + " bytes");
                packet.Skip(length - used); // 새 칸을 덧붙인 빌드와도 섞여 돈다
                Applied++;
            }
        }
        catch (NetReadException e)
        {
            Malformed++;
            Debug.LogWarning($"[NetSync] Malformed packet from actor {fromSlot}: {e.Message}");
        }
    }

    private INetSyncTarget Find(int id)
    {
        // 캐릭터 수(최대 십여 개)만큼만 훑는다 — 개체 번호가 켜진 뒤에 정해져도(PUN 생성 순서) 맞게 찾는다
        for (int i = 0; i < targets.Count; i++)
        {
            INetSyncTarget t = targets[i];
            if (t is Object unityObject && unityObject == null) continue;
            if (t.SyncId == id) return t;
        }
        return null;
    }
}

public static class NetSync
{
    private static readonly NetSyncBatch batch = new NetSyncBatch();

    public static NetSyncBatch Batch => batch;

    public static void Register(INetSyncTarget target)
    {
        batch.Add(target);
        NetSyncLoop.Ensure();
    }

    public static void Unregister(INetSyncTarget target) => batch.Remove(target);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => batch.Clear();
}

// 주기(GameSettings.CharacterSyncRate, 기본 초당 10번)마다 내 개체를 묶어 남에게 보내고, 받은 묶음을 푼다.
public sealed class NetSyncLoop : MonoBehaviour, IMessageHandler
{
    private static NetSyncLoop instance;
    private readonly NetWriter packet = new NetWriter(512);
    private INetMessenger attached;
    private float nextSendAt;

    public static int PacketsSent { get; private set; }   // 시험·로그용
    public static int LastEntries { get; private set; }
    public static int LastBytes { get; private set; }

    public static void Ensure()
    {
        if (instance != null || !Application.isPlaying) return;
        var go = new GameObject("[NetSyncLoop]") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(go);
        instance = go.AddComponent<NetSyncLoop>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        instance = null;
        PacketsSent = 0;
        LastEntries = 0;
        LastBytes = 0;
    }

    private void LateUpdate()
    {
        Attach();
        if (!Net.Session.InRoom || Time.unscaledTime < nextSendAt) return;
        int rate = GameSettings.Current != null ? Mathf.Max(1, GameSettings.Current.CharacterSyncRate) : 10;
        nextSendAt = Time.unscaledTime + 1f / rate;

        LastEntries = NetSync.Batch.Write(packet, Net.Clock.Time);
        LastBytes = packet.Length;
        if (LastEntries == 0 || Net.Session.Players.Count < 2) return; // 혼자면 보낼 곳이 없다
        Net.Messages.Send(NetTarget.Others, NetEventCodes.EntitySync, packet, NetChannel.Unreliable);
        PacketsSent++;
    }

    // 방식(Photon·Steam·Local)이 바뀌면 새 메신저에 다시 등록한다
    private void Attach()
    {
        INetMessenger messenger = Net.Messages;
        if (attached == messenger) return;
        if (attached != null) attached.Unregister(NetEventCodes.EntitySync, this);
        attached = messenger;
        if (attached != null) attached.Register(NetEventCodes.EntitySync, this);
    }

    public void Handle(in MessageContext context, NetReader body)
    {
        if (context.IsLocal) return;
        NetSync.Batch.Read(body, Net.Session.ToSlot(context.From));
    }

    private void OnDestroy()
    {
        if (attached != null) attached.Unregister(NetEventCodes.EntitySync, this);
        attached = null;
        if (instance == this) instance = null;
    }
}
