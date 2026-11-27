using UnityEngine;

// 대기실 손 도구의 모습(Request1127 9부). 예전에는 녹음기를 손 뼈의 자식으로 만들어 크기가 캐릭터 뼈대 배율(쿠키 1, 다른 캐릭터 100)을 따랐다.
// 이제 캐릭터 뿌리 아래 소켓에 만들고 위치만 손을 따라간다(게임 안 손 아이템 HeldItemPresenter와 같은 방식).

// 추상화: 표시 담당(LobbyToolPresenter)은 도구 종류를 모르고 이것만 부른다.
public interface ILobbyToolLook
{
    LobbyHeldModel Build(Transform socket); // 소켓(캐릭터 뿌리 아래) 아래에 만든다 — 만들 수 없으면 null
}

// 공통 절차(상속): 아이템 정의로 모델을 만들고 HeldScale을 곱하고 세운 모습에서 크기를 잰다.
public abstract class LobbyToolLookBase : ILobbyToolLook
{
    protected abstract string ItemId { get; }

    public LobbyHeldModel Build(Transform socket)
    {
        ItemSO item = EscapeCatalogSO.Current != null ? EscapeCatalogSO.Current.Find(ItemId) : null;
        if (item == null || item.ModelPrefab == null || socket == null) return null;
        GameObject go = EscapeVisuals.CreateItemModel(item, socket); // 소켓 = 뿌리 아래 → 크기가 손 뼈 배율과 무관
        if (item.HeldScale != 1f) go.transform.localScale *= item.HeldScale;
        go.name = "Lobby" + ItemId;
        return new LobbyHeldModel(go, item.ModelPrefab.transform.localRotation);
    }
}

public sealed class RecorderLook : LobbyToolLookBase
{
    protected override string ItemId => "Recorder";
}

// 다형성: 도구 번호(LTool) → 모습. 대기실 도구가 늘면 클래스 하나와 여기 한 줄만 더한다.
public static class LobbyToolLook
{
    private static readonly ILobbyToolLook Recorder = new RecorderLook();

    public static ILobbyToolLook For(byte toolId) => toolId == LobbyRecorderTool.RecorderId ? Recorder : null;
}

// 손에 든 모델 하나(캡슐화): 세운 모습 기준 크기·가운데를 기억하고, 손을 따라가는 계산을 가진다(예전 LobbyToolPresenter.LateUpdate 계산을 옮김).
public sealed class LobbyHeldModel
{
    private readonly GameObject go;
    private readonly Quaternion baseRotation; // 프리팹 뿌리 회전(FBX 축 보정) — 몸 방향 회전 뒤에 곱한다
    private readonly float halfHeight;
    private readonly Vector3 localCenter;     // 모델 뿌리 기준 메시 가운데(피벗이 가운데가 아니다)

    public LobbyHeldModel(GameObject model, Quaternion prefabRotation)
    {
        go = model;
        baseRotation = prefabRotation;
        go.transform.rotation = baseRotation; // 세운 모습 기준으로 잰다
        halfHeight = MeasureHalfHeight(go, out Vector3 worldCenter);
        localCenter = go.transform.InverseTransformPoint(worldCenter);
    }

    public bool Alive => go != null;
    public float HalfHeight => halfHeight;
    public GameObject Root => go; // 시험용

    // 애니메이션이 끝난 뒤(LateUpdate): 주먹 끝 위에 세워 들고, 입에 댈 때는 주먹에 조금 꽂는다(§109 규칙 그대로).
    // 녹음기는 몸 방향으로 똑바로 세운다(손목 회전에 뒤집히지 않게).
    public void Follow(Vector3 elbow, Vector3 wrist, Vector3 bodyForward)
    {
        if (go == null) return;
        Vector3 tip = LobbyToolPresenter.FistTip(elbow, wrist);
        Vector3 dir = (tip - wrist).normalized;
        float upward = Mathf.Max(0f, (dir.y - 0.5f) * 2f); // 손이 위를 향하면(입에 댐) 주먹에 조금 꽂는다
        Vector3 at = tip + Vector3.up * halfHeight * 0.9f - dir * halfHeight * 1.6f * upward;
        Vector3 fwd = Vector3.ProjectOnPlane(bodyForward, Vector3.up);
        go.transform.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 1e-4f ? fwd : Vector3.forward, Vector3.up) * baseRotation;
        go.transform.position += at - go.transform.TransformPoint(localCenter); // 메시 가운데를 at에
    }

    public void Dispose()
    {
        if (go == null) return;
        if (Application.isPlaying) Object.Destroy(go);
        else Object.DestroyImmediate(go); // 에디터 시험
    }

    // 렌더러 bounds는 만든 직후에는 갱신 전일 수 있어 메시 경계 8 꼭짓점을 세계로 옮겨 잰다(모델 안쪽 회전·크기 포함).
    // 예전 LobbyToolPresenter.HalfHeight를 옮김.
    public static float MeasureHalfHeight(GameObject g, out Vector3 center)
    {
        Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
        float min = float.MaxValue, max = float.MinValue;
        foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Bounds b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 w = mf.transform.TransformPoint(c);
                lo = Vector3.Min(lo, w);
                hi = Vector3.Max(hi, w);
                min = Mathf.Min(min, w.y);
                max = Mathf.Max(max, w.y);
            }
        }
        center = max > min ? (lo + hi) * 0.5f : g.transform.position;
        return max > min ? (max - min) * 0.5f : 0.1f;
    }
}
