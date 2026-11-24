// 부서질 때 소리 내는 방법(Request1009Plan.md §99.7 — 다형성). 보통 물체는 그 자리 3D, 술래방(거대 괴물 등장)은 맵 전체 2D.
// DestructionPresenter는 어느 쪽인지 모르고 u.Sound.Play만 부른다.
public interface IDestructionSound
{
    void Play(DestructibleUnit u, FracturedModelSO set);
}

public sealed class LocalDestructionSound : IDestructionSound
{
    public static readonly LocalDestructionSound Instance = new LocalDestructionSound();
    public void Play(DestructibleUnit u, FracturedModelSO set) => GameAudio.PlayAt(DestructionPresenter.SoundFor(set, u.Grade), u.Center);
}

public sealed class MapWideDestructionSound : IDestructionSound
{
    public static readonly MapWideDestructionSound Instance = new MapWideDestructionSound();
    public void Play(DestructibleUnit u, FracturedModelSO set) => GameAudio.Play(SoundId.MonsterRoomCollapse);   // 술래방이 멀어도 모두에게(마녀 발소리처럼)
}
