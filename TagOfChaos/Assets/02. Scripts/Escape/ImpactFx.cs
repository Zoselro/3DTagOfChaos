using UnityEngine;

// Request1009Plan.md §93-6 아이템마다 다른 맞은 자리 효과(모든 화면, 입자는 코드로 — BazookaFx의 부드러운 텍스처·덩어리 도우미를 같이 쓴다).
// 예전에는 물풍선·스턴건·뿅망치가 모두 같은 효과(커졌다 사라지는 구 하나, ToolFx)였다.
//  · 물풍선: 고무가 찢어지며 "펑" — 찢어진 고무 조각 + 사방으로 튀는 물방울(늘어진 방울, 바닥에 튕김) + 물안개 + 바닥에 퍼지는 물 고리.
//  · 스턴건·뿅망치: 맞은 자리 효과 없음(ToolHitReceiver가 부르지 않는다). 맞은 사람 별은 그대로.
//  · 껌 수류탄: 네모난 입자 대신 진짜 수류탄 파편 — 각진 쇳조각(돌며 튕김) + 불티 + 작은 연기 + 둥근 껌 방울.
public static class ImpactFx
{
    private static readonly Color Water = new Color(0.35f, 0.72f, 1f);

    // ---------------- 물풍선 ----------------

    public static void BalloonPop(Vector3 at)
    {
        var go = new GameObject("BalloonPop");
        go.transform.position = at + Vector3.up * 0.15f;

        // 터지는 순간 하얀 번쩍임(아주 짧게)
        var flash = BazookaFx.NewSystem("Pop", go.transform, Vector3.zero, BazookaFx.SoftGlow());
        var fm = flash.main; fm.loop = false; fm.duration = 0.05f; fm.startLifetime = 0.08f; fm.startSpeed = 0f; fm.startSize = 1.6f; fm.startColor = new Color(0.85f, 0.95f, 1f, 0.9f);
        var fe = flash.emission; fe.rateOverTime = 0f; fe.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
        var fs = flash.shape; fs.enabled = false;
        flash.Play();

        // 찢어진 고무 조각: 휘어진 얇은 띠가 돌며 날아가 떨어진다
        var shred = BazookaFx.NewSystem("RubberShreds", go.transform, Vector3.zero, Rubber());
        var sm = shred.main; sm.loop = false; sm.duration = 0.05f; sm.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f); sm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
        sm.gravityModifier = 1.4f; sm.startRotation3D = true; sm.startRotationX = sm.startRotationY = sm.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var se = shred.emission; se.rateOverTime = 0f; se.SetBursts(new[] { new ParticleSystem.Burst(0f, 9) });
        var ss = shred.shape; ss.shapeType = ParticleSystemShapeType.Sphere; ss.radius = 0.15f;
        var sr = shred.rotationOverLifetime; sr.enabled = true; sr.separateAxes = true; sr.x = sr.y = sr.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
        BazookaFx.Drag(shred, 2.5f);
        var sc = shred.collision; sc.enabled = true; sc.type = ParticleSystemCollisionType.World; sc.bounce = 0.15f; sc.dampen = 0.7f; sc.quality = ParticleSystemCollisionQuality.Low;
        var ssz = shred.sizeOverLifetime; ssz.enabled = true; ssz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
        var srr = shred.GetComponent<ParticleSystemRenderer>(); srr.renderMode = ParticleSystemRenderMode.Mesh; srr.SetMeshes(ShredMeshes()); srr.sharedMaterial = Rubber();
        shred.Play();

        // 물방울: 사방으로 튀는 늘어진 방울(빠르게 → 끌려 느려지고 떨어져 바닥에 튕긴다)
        var drops = BazookaFx.NewSystem("WaterDrops", go.transform, Vector3.zero, BazookaFx.SoftGlow());
        var dm = drops.main; dm.loop = false; dm.duration = 0.06f; dm.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
        dm.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9f); dm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        dm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.9f, 1f, 1f), new Color(0.3f, 0.65f, 1f, 1f)); dm.gravityModifier = 2f;
        var de = drops.emission; de.rateOverTime = 0f; de.SetBursts(new[] { new ParticleSystem.Burst(0f, 60), new ParticleSystem.Burst(0.03f, 25) });
        var ds = drops.shape; ds.shapeType = ParticleSystemShapeType.Sphere; ds.radius = 0.2f;
        var dc = drops.collision; dc.enabled = true; dc.type = ParticleSystemCollisionType.World; dc.bounce = 0.2f; dc.dampen = 0.6f; dc.lifetimeLoss = 0.4f; dc.quality = ParticleSystemCollisionQuality.Low;
        var dcol = drops.colorOverLifetime; dcol.enabled = true; dcol.color = BazookaFx.Fade(Color.white, new Color(0.6f, 0.85f, 1f));
        var drr = drops.GetComponent<ParticleSystemRenderer>(); drr.renderMode = ParticleSystemRenderMode.Stretch; drr.velocityScale = 0.06f; drr.lengthScale = 1.6f;
        drops.Play();

        // 물안개: 옅은 하늘색 뭉게가 잠깐 퍼지고 사라진다
        var mist = BazookaFx.NewSystem("Mist", go.transform, Vector3.zero, BazookaFx.SoftSmoke());
        var mm = mist.main; mm.loop = false; mm.duration = 0.1f; mm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        mm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f); mm.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        mm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.94f, 1f), new Color(0.7f, 0.86f, 1f)); mm.gravityModifier = 0.15f;
        var me = mist.emission; me.rateOverTime = 0f; me.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
        var ms = mist.shape; ms.shapeType = ParticleSystemShapeType.Sphere; ms.radius = 0.25f;
        var msz = mist.sizeOverLifetime; msz.enabled = true; msz.size = new ParticleSystem.MinMaxCurve(1f, BazookaFx.EaseOut(0.6f, 2f));
        var mcol = mist.colorOverLifetime; mcol.enabled = true; mcol.color = BazookaFx.SmokeFade(Color.white, new Color(0.8f, 0.92f, 1f), 0.5f);
        BazookaFx.Puffy(mist, 40f);
        BazookaFx.Drag(mist, 5f);
        mist.Play();

        // 바닥 물 고리: 땅에 납작하게 퍼지며 옅어진다(땅이 가까울 때만)
        if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var ring = BazookaFx.NewSystem("Puddle", go.transform, Vector3.zero, BazookaFx.SoftGlow());
            ring.transform.position = hit.point + hit.normal * 0.03f;
            var rm = ring.main; rm.loop = false; rm.duration = 0.05f; rm.startLifetime = 0.55f; rm.startSpeed = 0f; rm.startSize = 1.2f;
            rm.startColor = new Color(0.5f, 0.8f, 1f, 0.7f);
            var re = ring.emission; re.rateOverTime = 0f; re.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var rs = ring.shape; rs.enabled = false;
            var rsz = ring.sizeOverLifetime; rsz.enabled = true; rsz.size = new ParticleSystem.MinMaxCurve(1f, BazookaFx.EaseOut(0.5f, 2.6f));
            var rcol = ring.colorOverLifetime; rcol.enabled = true; rcol.color = BazookaFx.Fade(Color.white, Water);
            var rr = ring.GetComponent<ParticleSystemRenderer>(); rr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ring.Play();
        }
        Object.Destroy(go, 2.2f);
    }

    // ---------------- 껌 수류탄 ----------------

    public static void GumShrapnel(Vector3 at, bool hitMonster)
    {
        var go = new GameObject("GumGrenadeBurst");
        go.transform.position = at + Vector3.up * 0.2f;

        // 짧은 번쩍임 + 빛
        var flash = BazookaFx.NewSystem("Flash", go.transform, Vector3.zero, BazookaFx.SoftGlow());
        var fm = flash.main; fm.loop = false; fm.duration = 0.05f; fm.startLifetime = 0.1f; fm.startSpeed = 0f; fm.startSize = 3.2f; fm.startColor = new Color(1f, 0.8f, 0.95f, 1f);
        var fe = flash.emission; fe.rateOverTime = 0f; fe.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
        var fs = flash.shape; fs.enabled = false;
        flash.Play();

        // 쇳조각: 각진 얇은 파편(여러 모양)이 빠르게 돌며 날아가 땅에 튕긴다
        var metal = BazookaFx.NewSystem("Shrapnel", go.transform, Vector3.zero, Metal());
        var mm = metal.main; mm.loop = false; mm.duration = 0.05f; mm.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
        mm.startSpeed = new ParticleSystem.MinMaxCurve(6f, 13f); mm.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
        mm.gravityModifier = 2.4f; mm.startRotation3D = true; mm.startRotationX = mm.startRotationY = mm.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var me = metal.emission; me.rateOverTime = 0f; me.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(hitMonster ? 28 : 22)) });
        var ms = metal.shape; ms.shapeType = ParticleSystemShapeType.Hemisphere; ms.radius = 0.15f;
        var mr = metal.rotationOverLifetime; mr.enabled = true; mr.separateAxes = true; mr.x = mr.y = mr.z = new ParticleSystem.MinMaxCurve(-14f, 14f);
        var mc = metal.collision; mc.enabled = true; mc.type = ParticleSystemCollisionType.World; mc.bounce = 0.35f; mc.dampen = 0.5f; mc.quality = ParticleSystemCollisionQuality.Low;
        var msz = metal.sizeOverLifetime; msz.enabled = true; msz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
        var mrr = metal.GetComponent<ParticleSystemRenderer>(); mrr.renderMode = ParticleSystemRenderMode.Mesh; mrr.SetMeshes(ShardMeshes()); mrr.sharedMaterial = Metal();
        metal.Play();

        // 보라 껍데기 조각(겉 껌 포장) — 같은 각진 모양, 더 적게
        var shell = BazookaFx.NewSystem("ShellBits", go.transform, Vector3.zero, Shell());
        var hm = shell.main; hm.loop = false; hm.duration = 0.05f; hm.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        hm.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f); hm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        hm.gravityModifier = 2f; hm.startRotation3D = true; hm.startRotationX = hm.startRotationY = hm.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var he = shell.emission; he.rateOverTime = 0f; he.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
        var hs = shell.shape; hs.shapeType = ParticleSystemShapeType.Hemisphere; hs.radius = 0.15f;
        var hr = shell.rotationOverLifetime; hr.enabled = true; hr.separateAxes = true; hr.x = hr.y = hr.z = new ParticleSystem.MinMaxCurve(-10f, 10f);
        var hc = shell.collision; hc.enabled = true; hc.type = ParticleSystemCollisionType.World; hc.bounce = 0.25f; hc.dampen = 0.6f; hc.quality = ParticleSystemCollisionQuality.Low;
        var hrr = shell.GetComponent<ParticleSystemRenderer>(); hrr.renderMode = ParticleSystemRenderMode.Mesh; hrr.SetMeshes(ShardMeshes()); hrr.sharedMaterial = Shell();
        shell.Play();

        // 불티: 짧은 빛 줄
        var sparks = BazookaFx.NewSystem("Sparks", go.transform, Vector3.zero, BazookaFx.SoftGlow());
        var km = sparks.main; km.loop = false; km.duration = 0.05f; km.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        km.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f); km.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
        km.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.6f), new Color(1f, 0.6f, 0.3f)); km.gravityModifier = 1f;
        var ke = sparks.emission; ke.rateOverTime = 0f; ke.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });
        var ks = sparks.shape; ks.shapeType = ParticleSystemShapeType.Hemisphere; ks.radius = 0.1f;
        var kcol = sparks.colorOverLifetime; kcol.enabled = true; kcol.color = BazookaFx.Fade(Color.white, new Color(1f, 0.4f, 0.1f));
        var krr = sparks.GetComponent<ParticleSystemRenderer>(); krr.renderMode = ParticleSystemRenderMode.Stretch; krr.velocityScale = 0.035f; krr.lengthScale = 1.4f;
        sparks.Play();

        // 둥근 껌 방울: 부드러운 분홍 점(네모가 아니다)이 튀어 떨어진다
        var gum = BazookaFx.NewSystem("GumBlobs", go.transform, Vector3.zero, BazookaFx.SoftGlow());
        var gm = gum.main; gm.loop = false; gm.duration = 0.1f; gm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        gm.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f); gm.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.34f);
        gm.startColor = new ParticleSystem.MinMaxGradient(GumTrapPresenter.GumColor, new Color(0.85f, 0.45f, 0.95f)); gm.gravityModifier = 2f;
        var ge = gum.emission; ge.rateOverTime = 0f; ge.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(hitMonster ? 26 : 18)) });
        var gs = gum.shape; gs.shapeType = ParticleSystemShapeType.Hemisphere; gs.radius = 0.25f;
        var gcol = gum.colorOverLifetime; gcol.enabled = true; gcol.color = BazookaFx.Fade(Color.white, Color.white);
        gum.Play();

        // 작은 연기
        var smk = BazookaFx.NewSystem("Smoke", go.transform, Vector3.up * 0.2f, BazookaFx.SoftSmoke());
        var sm = smk.main; sm.loop = false; sm.duration = 0.15f; sm.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.5f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f); sm.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.86f, 0.92f), new Color(0.98f, 0.95f, 0.98f)); sm.gravityModifier = -0.05f;
        var sme = smk.emission; sme.rateOverTime = 0f; sme.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });
        var sms = smk.shape; sms.shapeType = ParticleSystemShapeType.Hemisphere; sms.radius = 0.4f;
        var smz = smk.sizeOverLifetime; smz.enabled = true; smz.size = new ParticleSystem.MinMaxCurve(1f, BazookaFx.EaseOut(0.6f, 2.2f));
        var smc = smk.colorOverLifetime; smc.enabled = true; smc.color = BazookaFx.SmokeFade(new Color(0.85f, 0.8f, 0.86f), Color.white, 0.55f);
        BazookaFx.Puffy(smk, 25f);
        BazookaFx.Drag(smk, 3f);
        smk.Play();

        var light = new GameObject("Flash").AddComponent<Light>();
        light.transform.SetParent(go.transform, false);
        light.type = LightType.Point; light.color = new Color(1f, 0.7f, 0.9f); light.range = 9f; light.intensity = 3f;
        light.gameObject.AddComponent<BazookaFx.FadeLight>();
        Object.Destroy(go, 3f);
    }

    // ---------------- 재질·메시(한 번만 만든다) ----------------

    private static Material rubber, metal, shell;

    private static Material Rubber()
    {
        if (rubber == null) { rubber = new Material(Shader.Find("Standard")) { name = "FX_BalloonRubber" }; rubber.color = new Color(0.45f, 0.75f, 1f); rubber.SetFloat("_Glossiness", 0.75f); }
        return rubber;
    }

    private static Material Metal()
    {
        if (metal == null) { metal = new Material(Shader.Find("Standard")) { name = "FX_GrenadeMetal" }; metal.color = new Color(0.42f, 0.42f, 0.45f); metal.SetFloat("_Metallic", 0.85f); metal.SetFloat("_Glossiness", 0.55f); }
        return metal;
    }

    private static Material Shell()
    {
        if (shell == null) { shell = new Material(Shader.Find("Standard")) { name = "FX_GrenadeShell" }; shell.color = GumTrapPresenter.GumColor; shell.SetFloat("_Glossiness", 0.5f); }
        return shell;
    }

    private static Mesh[] shards, shreds;

    // 각진 쇳조각 4종: 들쭉날쭉한 다각형(5~7각)을 얇게 뽑은 판(면마다 꼭짓점을 따로 — 각진 그림자).
    public static Mesh[] ShardMeshes()
    {
        if (shards != null) return shards;
        shards = new Mesh[4];
        var rng = new System.Random(9306);
        for (int k = 0; k < shards.Length; k++)
        {
            int n = 5 + k % 3;
            var ring = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = (i + (float)rng.NextDouble() * 0.6f) / n * Mathf.PI * 2f;
                float r = 0.25f + (float)rng.NextDouble() * 0.3f;
                ring[i] = new Vector2(Mathf.Cos(a) * r * (1f + 0.6f * (k % 2)), Mathf.Sin(a) * r);   // 길쭉한 것과 넓적한 것
            }
            float th = 0.06f + 0.03f * k;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c) { int s = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c); tris.Add(s); tris.Add(s + 1); tris.Add(s + 2); }
            // 위·아래 면(살짝 비틀어 평평하지 않게)
            Vector3 top0 = new Vector3(0f, th, 0f), bot0 = new Vector3(0f, -th, 0f);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = ring[i], q = ring[(i + 1) % n];
                float tw = (i % 2 == 0 ? 0.04f : -0.03f);
                Vector3 pt = new Vector3(p.x, th + tw, p.y), qt = new Vector3(q.x, th - tw, q.y);
                Vector3 pb = new Vector3(p.x, -th + tw, p.y), qb = new Vector3(q.x, -th - tw, q.y);
                Tri(top0, qt, pt);
                Tri(bot0, pb, qb);
                Tri(pt, qt, qb); Tri(pt, qb, pb);   // 옆면
            }
            var mesh = new Mesh { name = "GrenadeShard" + k };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            shards[k] = mesh;
        }
        return shards;
    }

    // 찢어진 고무 띠 3종: 휘어 말린 얇은 띠(앞뒤 양면).
    public static Mesh[] ShredMeshes()
    {
        if (shreds != null) return shreds;
        shreds = new Mesh[3];
        var rng = new System.Random(9307);
        for (int k = 0; k < shreds.Length; k++)
        {
            const int seg = 8;
            float len = 1f + 0.3f * k, curl = 1.2f + (float)rng.NextDouble() * 1.4f;
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, ang = (t - 0.5f) * curl;
                float w = 0.18f * (1f - 0.6f * Mathf.Abs(t - 0.5f) * 2f) + 0.04f * (float)rng.NextDouble();   // 끝이 가늘고 들쭉날쭉
                Vector3 c = new Vector3(Mathf.Sin(ang) * len * 0.5f / Mathf.Max(curl, 0.01f) * 2f, (1f - Mathf.Cos(ang)) * 0.4f, 0f);
                verts.Add(c + new Vector3(0f, 0f, -w)); verts.Add(c + new Vector3(0f, 0f, w));
            }
            int front = verts.Count;
            for (int i = 0; i < front; i++) verts.Add(verts[i]);   // 뒷면용 복사
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2;
                tris.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
                tris.AddRange(new[] { front + a, front + a + 2, front + a + 1, front + a + 1, front + a + 2, front + a + 3 });
            }
            var mesh = new Mesh { name = "BalloonShred" + k };
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            shreds[k] = mesh;
        }
        return shreds;
    }
}
