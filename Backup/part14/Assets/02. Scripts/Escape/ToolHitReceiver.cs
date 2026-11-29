using System.Collections.Generic;
// using Photon.Pun; // §115 S7
using UnityEngine;
using UnityEngine.SceneManagement;
using TagOfChaos.Networking;

// 방장이 승인한 도구 명중(NetEventCodes.ToolHit) 처리. 모든 클라이언트가 효과를 보여주고(물풍선 물방울·터짐, 기절 별),
// 맞은 사람 본인만 자기 상태를 바꾼다: 기절, 손에 든 아이템 하나 떨어뜨리기(D20).
// 쓴 사람이 아닌 화면은 그 사람의 던지기·휘두르기 동작을 튼다(PlayerActionPose, §45.4). 물풍선은 방장이 정한 맞는 시각(hitAt)에
// 대상에게 닿고 그때 갇힌다(§45.7) — 물풍선 색칠은 없앴다(§45.8 Q2).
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

        // 던진·쏜 사람 손에서 날아가는 모습. 물풍선은 떨어진 순간에 명중 처리를 한다.
        int senderActor = d[1] is int sender ? sender : -1;
        double hitAt = d.Length > 5 && d[5] is double at ? at : Net.Clock.Time;
        IGameCharacter user = FindCharacter(senderActor);
        Vector3? from = HandOf(user);
        // 쓴 사람은 누르는 순간 이미 들었다(ToolUser.Use). 다른 사람은 그 손에서 3D로(S5).
        bool mine = NetPlayer.Local != null && senderActor == Net.Session.LocalSlot();
        bool thrownObject = d.Length > 7 && d[7] is int;
        if (!mine && !thrownObject) GameAudio.PlayAt(ToolUser.UseSound(item.Tool.Kind), from ?? point);
        bool knock = d.Length > 6 && d[6] is bool k && k;
        // 던진 물체가 끝났다(§70.3): 날아가는 모습·던지는 동작·소리는 ProjectileSystem이 이미 보였다. 그 자리로 옮겨 지우고 효과만.
        if (d.Length > 7 && d[7] is int projectileId)
        {
            if (!finishedProjectiles.Add(projectileId)) return;
            if (ProjectileSystem.Instance != null) ProjectileSystem.Instance.OnFinished(projectileId, point);
            Apply(item, targets, point, color, hitAt, knock);
            return;
        }
        if (!mine && user != null && user.gameObject.TryGetComponent(out PlayerActionPose pose))
        {
            if (item.Tool.IsThrown) pose.Play(PlayerActionPose.OneShot.Throw);
            else if (item.Tool.Kind == ToolKind.Hammer) pose.Play(PlayerActionPose.OneShot.Swing);
            else if (item.Tool.Kind == ToolKind.StunGun) pose.Kick(); // 쏜 사람의 반동(§77 TP2)
            // else if (item.Tool.Kind == ToolKind.BoxingGlove) pose.Play(color == 1 ? PlayerActionPose.OneShot.PunchL : PlayerActionPose.OneShot.PunchR); // 어느 손인지 = 요청 B 칸(§75 C1) — §90 G6 폐기
        }
        // 물풍선·섬광탄은 투사체(ProjectileSystem)로만 날아간다 — 옛 포물선 연출(ToolShotFx.ThrowBalloon/ThrowCanister)은 지웠다(§74 P1).
        if (item.Tool.Kind == ToolKind.StunGun && from.HasValue) ToolShotFx.Beam(from.Value, point, new Color(0.55f, 1f, 0.95f, 1f));
        Apply(item, targets, point, color, hitAt, knock);
    }

    // 나에게 쓰는 아이템(스케이트): 대상 목록의 쿠키에게(모든 화면 — 빠르기는 방장 이동 검사도 알아야 한다).
    private static void ApplySelf(int[] targets, System.Action<HideOrSeekPlayer> apply)
    {
        foreach (int viewId in targets)
        {
            NetEntity view = NetEntity.Find(viewId);
            if (view != null && view.TryGetComponent(out HideOrSeekPlayer cookie)) apply(cookie);
        }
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

    private static void Apply(ItemSO item, int[] targets, Vector3 point, int color, double hitAt, bool knock)
    {
        switch (item.Tool.Kind)
        {
            case ToolKind.SearchBomb:
                SearchBombFx.Burst(point, item.Tool.HitRadius);
                for (int i = 0; i < targets.Length; i++)
                {
                    NetEntity v = NetEntity.Find(targets[i]);
                    if (v != null) SearchBombFx.Cough(v.transform, 0.3f + i * 0.15f); // 기침(진짜 사람만 — 방장이 골랐다)
                }
                return;
            case ToolKind.Flashbang:
                FlashbangFx.Burst(point, item.Tool.HitRadius);
                GameAudio.PlayAt(SoundId.FlashBang, point); // '펑' — 모두(3D). '삐~'는 맞은 사람 본인만(FlashbangFx.Blind)
                break;
            case ToolKind.Skates: ApplySelf(targets, c => c.ApplySpeedBoost(item.Tool.SpeedMultiplier, item.Tool.EffectSeconds)); return;
            case ToolKind.Pumpkin: return; // 마차 소환·탑승·순간이동은 상태(Carriages)로 모든 화면이 그린다(PumpkinCarriagePresenter, §68.7)
            case ToolKind.ColaCannon: return; // 대포 설치·탑승·발사도 상태(Cannons)로(ColaCannonPresenter, §68.9)
            case ToolKind.Recorder: return; // 걷기·목소리는 상태(Decoys)로 모든 화면이 그린다
            case ToolKind.NoiseBomb:
                GameAudio.PlayAt(SoundId.StunHit, point);
                break;
        }
        if (item.Tool.Kind == ToolKind.Bazooka) BazookaFx.Explode(point);   // §90 B3 불꽃·연기·파편·소리·흔들림(모든 화면) — 기절은 아래 대상 반복이 그대로
        if (item.Tool.Kind == ToolKind.GumTrap)   // §90 G6 껌: 터지는 모습·소리만 — 느려짐·웅덩이는 상태(Slows·Puddles)로 GumTrapPresenter가 그린다
        {
            GumTrapPresenter.Splat(point, targets.Length > 0);
            GameAudio.PlayAt(SoundId.GumBurst, point);
            return;
        }
        bool balloon = item.Tool.Kind == ToolKind.WaterBalloon;
        // bool glove = item.Tool.Kind == ToolKind.BoxingGlove;
        bool glove = false;   // §90 G6 권투 글러브 폐기
        // if ((!balloon || targets.Length == 0) && item.Tool.Kind != ToolKind.Flashbang && item.Tool.Kind != ToolKind.Bazooka && !(glove && targets.Length == 0)) ToolFx.Play(item.Tool.Kind, point, item.Tint);
        // §93-6 맞은 자리 효과를 아이템마다: 물풍선 = 고무가 찢어지며 물이 터짐(사람에게 맞으면 갇히는 물방울이 대신), 스턴건·뿅망치 = 효과 없음.
        if (balloon && targets.Length == 0) ImpactFx.BalloonPop(point);
        // 맞은 곳 소리(모두, 3D): 물풍선은 늘 터지고, 스턴건·뿅망치는 누군가 맞았을 때만(S5)
        switch (item.Tool.Kind)
        {
            case ToolKind.WaterBalloon: GameAudio.PlayAt(SoundId.BalloonSplash, point); break;
            case ToolKind.StunGun: if (targets.Length > 0) GameAudio.PlayAt(SoundId.StunHit, point); break;
            case ToolKind.Hammer: if (targets.Length > 0) GameAudio.PlayAt(SoundId.HammerBonk, point); break;
            // case ToolKind.BoxingGlove: if (targets.Length > 0) GameAudio.PlayAt(SoundId.GlovePunch, point); break;   // §90 G6 폐기
        }

        foreach (int viewId in targets)
        {
            if (DecoyHit.IsDecoy(viewId))
            {
                // AI(§76 A7): 진짜 쿠키와 같은 별·물방울(위치 멈춤·도망은 방장 두뇌가 경로로)
                                if (!DecoyHit.CanHit(item.Tool.Kind) || !DecoyView.TryFind(DecoyHit.DecoyId(viewId), out DecoyView decoy) || decoy.Stun == null) continue;
                if (balloon) decoy.Stun.Trap(hitAt, item.Tool.StunSecondsCookie);
                else if (item.Tool.Kind == ToolKind.StunGun) decoy.Stun.Shock(item.Tool.StunSecondsCookie, knockdown: true);   // §99.8 AI도 감전돼 쓰러진다
                else decoy.Stun.Stun(item.Tool.StunSecondsCookie);
                continue;
            }
            NetEntity view = NetEntity.Find(viewId);
            if (view == null) continue;
            IGameCharacter character = view.GetComponent<IGameCharacter>();
            if (character == null) continue;

            bool isMonster = character.Role == CharacterRole.Monster;
            if (isMonster && !item.Tool.CanHitMonster) continue; // 스턴건만 괴물을 맞힌다(§59 AT4 — 옛 클라이언트·경합 대비)
            float seconds = isMonster ? item.Tool.StunSecondsMonster : item.Tool.StunSecondsCookie;
            // if (glove) seconds = knock ? GloveCombo.KnockSeconds : GloveCombo.FlinchSeconds; // 한 대 = 멈칫, 3초 안 3대 = 쓰러짐
            StunReceiver stun = view.GetComponent<StunReceiver>();
            if (stun != null)
            {
                if (balloon) stun.Trap(hitAt, seconds); // 5 m 공중의 물방울에 갇힘(§45.7)
                else if (item.Tool.Kind == ToolKind.StunGun) stun.Shock(seconds, knockdown: !isMonster);   // §99.8 쿠키·스파이는 쓰러짐, 술래는 전기만(Q6)
                else stun.Stun(seconds, stars: !glove || knock); // 모든 화면에 별 이펙트(글러브 멈칫은 별 없이), 본인은 움직임도 막힌다
            }
            if (item.Tool.Kind == ToolKind.Flashbang && view.IsMine) FlashbangFx.Blind(FlashbangFx.BlindSeconds); // 맞은 사람 본인 화면이 5초 하얗게(기절은 seconds 그대로, §69 B6)

            if (!view.IsMine || isMonster) continue;
            if (glove && !knock) continue; // 멈칫만으로는 손에 든 것을 떨어뜨리지 않는다
            if (item.Tool.Kind == ToolKind.Bazooka) continue; // §90 B3 폭발 둘레 기절은 손에 든 것을 떨어뜨리지 않는다
            PlayerInventory inv = view.GetComponent<PlayerInventory>();
            if (inv != null) inv.RequestDropHeld(); // 손에 든 아이템 하나만(D20)
        }
    }
}
