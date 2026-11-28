using UnityEngine;
using UnityEngine.UI;

// ParticleSystem 입자를 UI 사각형으로 그린다(Request1127 10부). ScreenSpaceOverlay Canvas는 모든 카메라 뒤에 그려져서
// 보통 ParticleSystemRenderer가 UI 위에 보이지 않는다 — 시뮬레이션(방출·수명·크기·색)은 ParticleSystem이, 그리기는 여기서.
// 시뮬레이션 공간 Local: 입자 위치가 곧 이 RectTransform 안의 UI 좌표다(ParticleSystem은 자식에 원점·회전 0으로 둔다).
// ParticleSystem(렌더러)과 CanvasRenderer는 한 GameObject에 함께 둘 수 없어서 따로 둔다.
// 최적화: 입자 버퍼는 한 번만 만들고, 살아 있는 입자가 있을 때만 메시를 다시 만든다.
public sealed class UiParticleGraphic : MaskableGraphic
{
    private ParticleSystem system;
    private ParticleSystem.Particle[] buffer;
    private Texture texture;
    private int drawn;

    public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;
    public int Drawn => drawn;

    public void Init(ParticleSystem source, Texture tex)
    {
        system = source;
        var r = source.GetComponent<ParticleSystemRenderer>();
        if (r != null) r.enabled = false; // 그리기는 이 Graphic이 한다
        buffer = new ParticleSystem.Particle[Mathf.Max(1, system.main.maxParticles)];
        texture = tex;
        raycastTarget = false;
        SetMaterialDirty();
    }

    private void LateUpdate()
    {
        if (system != null && (system.particleCount > 0 || drawn > 0)) SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh) => Fill(vh);

    // 입자마다 사각형 하나(꼭짓점 4개). 그린 입자 수를 돌려준다(시험용으로도 부른다).
    public int Fill(VertexHelper vh)
    {
        vh.Clear();
        drawn = 0;
        if (system == null || buffer == null) return 0;
        int n = system.GetParticles(buffer);
        for (int i = 0; i < n; i++)
        {
            ParticleSystem.Particle p = buffer[i];
            Vector2 c = p.position;
            float half = p.GetCurrentSize(system) * 0.5f;
            Color32 col = p.GetCurrentColor(system);
            float rad = -p.rotation * Mathf.Deg2Rad;
            Vector2 ax = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * half;
            Vector2 ay = new Vector2(-ax.y, ax.x);
            int v = vh.currentVertCount;
            vh.AddVert(c - ax - ay, col, new Vector2(0f, 0f));
            vh.AddVert(c - ax + ay, col, new Vector2(0f, 1f));
            vh.AddVert(c + ax + ay, col, new Vector2(1f, 1f));
            vh.AddVert(c + ax - ay, col, new Vector2(1f, 0f));
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
        drawn = n;
        return n;
    }
}
