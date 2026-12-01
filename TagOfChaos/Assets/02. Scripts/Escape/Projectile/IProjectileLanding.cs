// 투사체가 끝난 자리의 대상 계산(방장). ProjectileSystem이 구현하고 도구 동작(IToolBehavior.JudgeLanding)이 고른다.
public interface IProjectileLanding
{
    int[] RocketTargets();          // 바주카: 폭발(EscapeManager.BazookaExplode)
    int[] GumTargets();             // 껌 수류탄: 터진 자리의 술래
    int[] BalloonTargets();         // 물풍선: 직접 맞은 사람 + 터진 자리 둘레
    int[] ImpactOrAreaTargets();    // 그 밖: 닿으면 터지는 것은 직접 맞은 하나, 아니면 둘레
    void GumLanded(int[] targets);  // 껌: 맞은 술래 느려짐 또는 웅덩이(EscapeManager.GumLanded)
}
