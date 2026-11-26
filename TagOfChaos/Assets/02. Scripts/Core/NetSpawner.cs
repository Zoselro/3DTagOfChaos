using System;
using System.Collections.Generic;
using TagOfChaos.Networking;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// 예전 PhotonNetwork.Instantiate/Destroy 자리(Request1009Plan.md §115 S4c).
public interface INetSpawner
{
    GameObject Spawn(string prefabName, Vector3 position, Quaternion rotation);
    void Despawn(GameObject target);
}

// 프리팹을 이름으로 찾는 곳(지금은 Resources — 시험·Addressables로 바꿀 수 있게 분리)
public interface INetPrefabSource
{
    GameObject Load(string prefabName);
}

public sealed class ResourcesPrefabSource : INetPrefabSource
{
    private readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>(StringComparer.Ordinal);

    public GameObject Load(string prefabName)
    {
        if (string.IsNullOrEmpty(prefabName)) return null;
        if (!cache.TryGetValue(prefabName, out GameObject prefab) || prefab == null)
            cache[prefabName] = prefab = Resources.Load<GameObject>(prefabName);
        return prefab;
    }
}

// 주인이 만들고(번호 = 주인 번호 × 1000 + k) 남에게 알린다. PUN의 방 이벤트 캐시 대신:
//  - 늦게 들어온 사람에게는 주인이 자기 개체를 다시 알린다(PlayerJoined)
//  - 받는 쪽이 아직 그 씬이 아니면(씬 로드 중) 그 씬이 열릴 때 만든다 — 옛 씬의 개체가 대기실에 생기지 않는다
//  - 나간 사람의 개체는 모두 지운다(예전 CleanupCacheOnLeave)
// 받을 때 주인이 보낸 생성만, 주인·방장이 보낸 삭제만 받는다(가짜 캐릭터 막기).
public sealed class NetSpawner : INetSpawner, IDisposable
{
    private readonly INetPrefabSource prefabs;
    private readonly List<NetEntity> owned = new List<NetEntity>();
    private readonly List<object[]> pending = new List<object[]>();
    private readonly NetEventListener listener;
    private INetSession session;
    private int nextLocal = 1;

    public int Spawned { get; private set; }      // 시험·로그용
    public int Created { get; private set; }
    public int Rejected { get; private set; }
    public int Despawned { get; private set; }
    public int Resent { get; private set; }
    public int PendingCount => pending.Count;

    public NetSpawner(INetPrefabSource prefabs)
    {
        this.prefabs = prefabs ?? throw new ArgumentNullException(nameof(prefabs));
        listener = new NetEventListener(OnEvent, NetEventCodes.EntitySpawn, NetEventCodes.EntityDespawn);
        SceneManager.sceneLoaded += OnSceneLoaded;
        Net.BackendReady += OnBackendReady;
        Attach();
    }

    public void Dispose()
    {
        listener.Disable();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Net.BackendReady -= OnBackendReady;
        SetSession(null);
    }

    public GameObject Spawn(string prefabName, Vector3 position, Quaternion rotation)
    {
        Attach();
        int slot = Net.Session.LocalSlot();
        if (!Net.Session.InRoom || slot <= 0)
        {
            Debug.LogWarning($"[NetSpawner] Not in a room — '{prefabName}' was not spawned.");
            return null;
        }
        int id = AllocateId(slot);
        GameObject go = Create(prefabName, id, slot, position, rotation);
        if (go == null) return null;
        owned.Add(go.GetComponent<NetEntity>());
        NetEvents.Send(NetEventCodes.EntitySpawn, Payload(id, slot, prefabName, position, rotation), NetTarget.Others);
        Spawned++;
        return go;
    }

    public void Despawn(GameObject target)
    {
        if (target == null) return;
        NetEntity entity = target.GetComponent<NetEntity>();
        if (entity == null || entity.ViewID == 0) { Object.Destroy(target); return; }
        if (!entity.IsMine && !Net.Session.IsHost)
        {
            Debug.LogWarning($"[NetSpawner] Only the owner or the host can remove object {entity.ViewID} ({target.name}).");
            return;
        }
        NetEvents.Send(NetEventCodes.EntityDespawn, entity.ViewID, NetTarget.Others);
        Object.Destroy(target);
        Despawned++;
    }

    // ---------------- 받기 ----------------

    private void OnEvent(NetEvent e)
    {
        if (e.Code == NetEventCodes.EntityDespawn)
        {
            if (!(e.Data is int id)) { Rejected++; return; }
            pending.RemoveAll(p => (int)p[0] == id);
            NetEntity entity = NetEntity.Find(id);
            if (entity == null) return;
            if (e.Sender != entity.OwnerActorNr && !e.FromHost) { Rejected++; return; }
            Object.Destroy(entity.gameObject);
            Despawned++;
            return;
        }

        if (!TryRead(e.Data, out int spawnId, out int owner, out string prefab, out Vector3 position, out Quaternion rotation, out string scene)
            || owner != e.Sender || spawnId / NetEntity.IdsPerPlayer != owner)
        {
            Rejected++;
            Debug.LogWarning($"[NetSpawner] Rejected a spawn from actor {e.Sender} (only the owner may create its own objects).");
            return;
        }
        if (NetEntity.Find(spawnId) != null) return; // 이미 있다(다시 알림)
        if (scene != SceneManager.GetActiveScene().name)
        {
            pending.RemoveAll(p => (int)p[0] == spawnId);
            pending.Add((object[])e.Data); // 그 씬이 열리면 만든다
            return;
        }
        if (Create(prefab, spawnId, owner, position, rotation) != null) Created++;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || pending.Count == 0) return;
        var ready = new List<object[]>();
        foreach (object[] p in pending)
            if (TryRead(p, out _, out _, out _, out _, out _, out string forScene) && forScene == scene.name) ready.Add(p);
        pending.Clear(); // 다른 씬을 기다리던 것은 버린다(그 씬은 지나갔다 — 주인이 새 씬에서 새로 만든다)
        foreach (object[] p in ready)
            if (TryRead(p, out int id, out int owner, out string prefab, out Vector3 position, out Quaternion rotation, out _)
                && NetEntity.Find(id) == null && Create(prefab, id, owner, position, rotation) != null) Created++;
    }

    private void OnPlayerJoined(PlayerId player)
    {
        owned.RemoveAll(e => e == null);
        foreach (NetEntity e in owned)
        {
            NetEvents.Send(NetEventCodes.EntitySpawn, Payload(e.ViewID, e.OwnerActorNr, e.PrefabName, e.transform.position, e.transform.rotation), NetTarget.Only(player));
            Resent++;
        }
    }

    private void OnPlayerLeft(PlayerId player)
    {
        int slot = Net.Session.ToSlot(player);
        if (slot <= 0) return;
        pending.RemoveAll(p => p.Length > 1 && p[1] is int owner && owner == slot);
        foreach (NetEntity e in NetEntity.Snapshot())
            if (e.IsSpawned && e.OwnerActorNr == slot) { Object.Destroy(e.gameObject); Despawned++; }
    }

    // ---------------- 공통 ----------------

    private GameObject Create(string prefabName, int id, int owner, Vector3 position, Quaternion rotation)
    {
        GameObject prefab = prefabs.Load(prefabName);
        if (prefab == null || prefab.GetComponent<NetEntity>() == null)
        {
            Debug.LogWarning($"[NetSpawner] Prefab '{prefabName}' is missing or has no NetEntity.");
            return null;
        }
        // 꺼진 부모 아래 만들어 번호·주인을 정한 뒤 켠다 — Awake·OnEnable이 IsMine·ViewID를 바로 쓴다(예전 PUN 순서)
        var holder = new GameObject("[NetSpawnHolder]");
        holder.SetActive(false);
        GameObject go = Object.Instantiate(prefab, position, rotation, holder.transform);
        go.GetComponent<NetEntity>().BindSpawned(id, owner, prefabName);
        go.transform.SetParent(null, true);
        Object.Destroy(holder);
        return go;
    }

    private int AllocateId(int slot)
    {
        for (int i = 0; i < NetEntity.IdsPerPlayer - 1; i++)
        {
            int candidate = slot * NetEntity.IdsPerPlayer + nextLocal;
            nextLocal = nextLocal % (NetEntity.IdsPerPlayer - 1) + 1;
            if (NetEntity.Find(candidate) == null) return candidate;
        }
        throw new InvalidOperationException("[NetSpawner] No free object id for actor " + slot);
    }

    private static object[] Payload(int id, int owner, string prefab, Vector3 position, Quaternion rotation) =>
        new object[] { id, owner, prefab, position, rotation, SceneManager.GetActiveScene().name };

    private static bool TryRead(object data, out int id, out int owner, out string prefab, out Vector3 position, out Quaternion rotation, out string scene)
    {
        id = owner = 0; prefab = scene = null; position = default; rotation = Quaternion.identity;
        if (!(data is object[] d) || d.Length < 6 || !(d[0] is int i) || !(d[1] is int o) || !(d[2] is string p)
            || !(d[3] is Vector3 pos) || !(d[4] is Quaternion rot) || !(d[5] is string s)) return false;
        id = i; owner = o; prefab = p; position = pos; rotation = rot; scene = s;
        return true;
    }

    // 방식(Photon·Steam·Local)이 바뀌면 받는 곳·세션 알림을 다시 건다
    private void OnBackendReady(INetBackend backend) => Attach();

    private void Attach()
    {
        listener.Enable();
        SetSession(Net.Session);
    }

    private void SetSession(INetSession next)
    {
        if (session == next) return;
        if (session != null)
        {
            session.PlayerJoined -= OnPlayerJoined;
            session.PlayerLeft -= OnPlayerLeft;
        }
        session = next;
        if (session != null)
        {
            session.PlayerJoined += OnPlayerJoined;
            session.PlayerLeft += OnPlayerLeft;
        }
    }
}

// 게임 코드가 부르는 창구
public static class NetEntities
{
    private static NetSpawner spawner;

    public static NetSpawner Spawner => spawner ?? (spawner = new NetSpawner(new ResourcesPrefabSource()));

    public static GameObject Spawn(string prefabName, Vector3 position, Quaternion rotation) => Spawner.Spawn(prefabName, position, rotation);

    public static void Despawn(GameObject target) => Spawner.Despawn(target);

    // 생성을 받는 쪽도 처음부터 듣고 있어야 한다
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ListenOnPlay() => _ = Spawner;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        spawner?.Dispose();
        spawner = null;
    }
}
