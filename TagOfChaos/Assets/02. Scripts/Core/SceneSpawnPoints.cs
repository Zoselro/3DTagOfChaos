using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 씬에 배치된 스폰 지점 오브젝트 이름과 조회를 한 곳에 모은다(research.md §12 E3). 예전에는 스폰·리스폰·개발용
// 스포너가 같은 이름을 각자 문자열로 들고 있어 한 곳만 바뀌면 조용히 스폰이 실패했다.
public static class SceneSpawnPoints
{
    public const string Cookie = "PlayerSpawnPos";
    public const string Monster = "MonsterSpawnPos";

    // 스폰 지점은 씬에 고정이라 씬마다 한 번만 찾는다(research.md V-13 — 방장 판정이 0.2초마다 부르던 GameObject.Find).
    // 없는 지점도 기억한다(대기실의 사분면 지점 등). 찾아 둔 오브젝트가 파괴됐으면 다시 찾는다.
    private static int cachedScene = -1;
    private static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

    public static GameObject Find(string name)
    {
        int scene = SceneManager.GetActiveScene().handle;
        if (scene != cachedScene)
        {
            cache.Clear();
            cachedScene = scene;
        }
        if (cache.TryGetValue(name, out GameObject go) && (ReferenceEquals(go, null) || go != null)) return go;
        go = GameObject.Find(name);
        cache[name] = go;
        return go;
    }

    // 스폰 지점 주변에서 다른 캐릭터·오브젝트와 겹치지 않는 위치를 찾는다. 지점이 없으면 false.
    public static bool TryFindClearPosition(string spawnPointName, float range, out Vector3 position)
    {
        GameObject spawnPoint = Find(spawnPointName);
        if (spawnPoint == null)
        {
            position = default;
            return false;
        }
        position = SpawnPositionFinder.FindClearPosition(spawnPoint.transform.position, range);
        return true;
    }
}
