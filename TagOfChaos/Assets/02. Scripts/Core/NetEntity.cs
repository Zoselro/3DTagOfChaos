using System.Collections.Generic;
using TagOfChaos.Networking;
using UnityEngine;

// PhotonView 자리(Request1009Plan.md §115 S4c). 네트워크로 함께 보는 개체 하나에 붙는다 — Photon이든 Steam이든 같은 코드.
// 바꾸는 범위를 줄이려고 게임 코드가 쓰던 이름(ViewID·IsMine·Owner·OwnerActorNr·IsRoomView·Find)을 그대로 둔다.
// 번호는 PUN과 같은 구간: 장면에 놓인 개체 1~999(sceneId, 주인 = 방장), 생성한 개체 = 주인 번호 × 1000 + k(NetSpawner).
[DisallowMultipleComponent]
public sealed class NetEntity : MonoBehaviour
{
    public const int IdsPerPlayer = 1000;

    [SerializeField, Tooltip("장면에 놓인 개체의 고정 번호(1~999, 장면 안에서 겹치지 않게). 생성되는 프리팹은 0 — NetSpawner가 정한다.")]
    private int sceneId;

    private static readonly Dictionary<int, NetEntity> registry = new Dictionary<int, NetEntity>();

    private int id;
    private int ownerSlot;
    private string prefabName;

    public int ViewID => id;                                  // 예전 PhotonView.ViewID와 같은 값 구간
    public NetObjectId ObjectId => new NetObjectId(id);
    public bool IsRoomView => sceneId > 0;                    // 장면 개체 — 방장이 주인
    public bool IsSpawned => prefabName != null;
    public string PrefabName => prefabName;
    public int OwnerActorNr => IsRoomView ? Net.Session.HostSlot() : ownerSlot;
    public bool IsMine => IsRoomView ? Net.Session.IsHost : ownerSlot > 0 && ownerSlot == Net.Session.LocalSlot();

    // 플레이어 목록이 아직 Photon Player라 그 사이를 잇는다(S5에서 정리)
    public NetPlayer Owner => RoomState.PlayerOf(Net.Session.FromSlot(OwnerActorNr));

    public static int Count => registry.Count;   // 시험·로그용

    public static NetEntity Find(int id)
    {
        if (!registry.TryGetValue(id, out NetEntity entity)) return null;
        if (entity != null) return entity;
        registry.Remove(id); // 꺼짐 없이 사라진 개체
        return null;
    }

    // 지금 있는 개체들(나간 사람의 개체 정리 등) — 복사본을 돌려준다
    public static List<NetEntity> Snapshot()
    {
        var list = new List<NetEntity>(registry.Count);
        foreach (NetEntity e in registry.Values)
            if (e != null) list.Add(e);
        return list;
    }

    private void Awake()
    {
        if (sceneId > 0) Register(sceneId);
    }

    // NetSpawner만 부른다 — 켜지기(Awake) 전에 번호·주인을 정해 둔다(예전 PUN 생성 순서와 같게)
    internal void BindSpawned(int spawnedId, int owner, string prefab)
    {
        ownerSlot = owner;
        prefabName = prefab;
        Register(spawnedId);
    }

    private void Register(int newId)
    {
        if (id != 0 && registry.TryGetValue(id, out NetEntity current) && current == this) registry.Remove(id);
        id = newId;
        if (registry.TryGetValue(id, out NetEntity other) && other != null && other != this && IsSpawned)
            Debug.LogWarning($"[NetEntity] Object id {id} was already used by {other.name} — replaced by {name}.");
        registry[id] = this;
    }

    private void OnDestroy()
    {
        if (id != 0 && registry.TryGetValue(id, out NetEntity current) && current == this) registry.Remove(id);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => registry.Clear();
}
