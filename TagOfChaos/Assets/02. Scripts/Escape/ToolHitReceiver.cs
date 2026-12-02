using System.Collections.Generic;
// using Photon.Pun; // §115 S7
using UnityEngine;
using UnityEngine.SceneManagement;
using TagOfChaos.Networking;

// 방장이 승인한 도구 명중(NetEventCodes.ToolHit) 처리. 모든 클라이언트가 효과를 보여주고(물풍선 물방울·터짐, 기절 별),
// 맞은 사람 본인만 자기 상태를 바꾼다: 기절, 손에 든 아이템 하나 떨어뜨리기(D20).
// 쓴 사람이 아닌 화면은 그 사람의 던지기·휘두르기 동작을 튼다(PlayerActionPose, §45.4). 물풍선은 방장이 정한 맞는 시각(hitAt)에
// 대상에게 닿고 그때 갇힌다(§45.7).
// 섬광탄(§68 GP2)도 같은 시각표로 날아가 터지고, 맞은 사람 본인 화면은 하얗게 덮인다. 권투 글러브(§68 GP3)는 방장이 센 연타로
// 멈칫(0.2초) 또는 쓰러짐(3초)을 정해 보낸다(d[6]). 술래 수색 폭탄(§68 GP5)은 기절 없이 대상(진짜 사람)만 기침한다.
public static class ToolHitReceiver
{
    // 이번 씬에서 끝난 투척 번호 — 방장 교체 때 같은 투척이 두 번 끝나도 효과는 한 번만(research.md V-15).
    private static readonly HashSet<int> finishedProjectiles = new HashSet<int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ClearOnSceneLoad()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => finishedProjectiles.Clear(); // ProjectileSystem 번호는 씬마다 1부터

    public static bool IsFinishedProjectile(int projectileId) => finishedProjectiles.Contains(projectileId);

    public static void Handle(object data)
    {
        if (!(data is object[] d) || d.Length < 5 || !(d[0] is string itemId) || !(d[2] is int[] targets) || !(d[3] is Vector3 point)) return;
        int color = d[4] is int c ? c : 0;
        EscapeManager manager = EscapeManager.Instance;
        ItemSO item = manager != null ? manager.Catalog.Find(itemId) : null;
        if (item == null || !item.IsTool) return;
        IToolBehavior behavior = item.Tool.Behavior; // 도구별 동작(Escape/Tools/)

        // 던진·쏜 사람 손에서 날아가는 모습. 물풍선은 떨어진 순간에 명중 처리를 한다.
        int senderActor = d[1] is int sender ? sender : -1;
        double hitAt = d.Length > 5 && d[5] is double at ? at : Net.Clock.Time;
        IGameCharacter user = FindCharacter(senderActor);
        Vector3? from = HandOf(user);
        // 쓴 사람은 누르는 순간 이미 들었다(ToolUser.Use). 다른 사람은 그 손에서 3D로(S5).
        bool mine = NetPlayer.Local != null && senderActor == Net.Session.LocalSlot();
        bool thrownObject = d.Length > 7 && d[7] is int;
        if (!mine && !thrownObject) GameAudio.PlayAt(behavior.UseSound, from ?? point);
        bool knock = d.Length > 6 && d[6] is bool k && k;
        // 던진 물체가 끝났다(§70.3): 날아가는 모습·던지는 동작·소리는 ProjectileSystem이 이미 보였다. 그 자리로 옮겨 지우고 효과만.
        if (d.Length > 7 && d[7] is int projectileId)
        {
            if (!finishedProjectiles.Add(projectileId)) return;
            if (ProjectileSystem.Instance != null) ProjectileSystem.Instance.OnFinished(projectileId, point);
            behavior.PlayHit(new ToolHit(item, targets, point, color, hitAt, knock));
            return;
        }
        // 던지기·휘두르기·반동(§77 TP2) — 도구별 PlayUsePose
        if (!mine && user != null && user.gameObject.TryGetComponent(out PlayerActionPose pose)) behavior.PlayUsePose(pose);
        // 물풍선·섬광탄은 투사체(ProjectileSystem)로만 날아간다 — 옛 포물선 연출(ToolShotFx.ThrowBalloon/ThrowCanister)은 지웠다(§74 P1).
        if (from.HasValue) behavior.PlayShot(from.Value, point); // 스턴건 빛줄기
        // 효과·소리·맞은 사람 반응(예전 Apply의 switch 2개와 if 줄들)은 도구별 PlayHit(Escape/Tools/)
        behavior.PlayHit(new ToolHit(item, targets, point, color, hitAt, knock));
    }

    private static IGameCharacter FindCharacter(int actor)
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (CharacterRegistry.IsAlive(c) && c.View != null && c.View.Owner != null && c.View.Owner.ActorNumber == actor) return c;
        return null;
    }

    private static Vector3? HandOf(IGameCharacter c)
    {
        if (c == null) return null;
        return ToolShotFx.HandPosition(c.gameObject.transform);
    }
}
