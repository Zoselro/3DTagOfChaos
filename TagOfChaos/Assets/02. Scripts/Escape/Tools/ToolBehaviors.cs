using System;
using System.Collections.Generic;

// 종류 → 동작 표(다형성). 새 도구 = 클래스 하나 + Default에 한 줄. ToolBehaviorTests가 모든 ToolKind에 동작이 하나씩 있는지 지킨다.
// 찾기는 번호 배열이라 매 프레임 불러도 할당이 없다.
public sealed class ToolBehaviors
{
    public static readonly ToolBehaviors Default = new ToolBehaviors(
        new HammerBehavior(), new StunGunBehavior(), new WaterBalloonBehavior(), new SkatesBehavior(),
        new PumpkinBehavior(), new RecorderBehavior(), new DismantleBehavior(), new HeliHatBehavior(),
        new NoiseBombBehavior(), new FlashbangBehavior(), new SearchBombBehavior(), new ColaCannonBehavior(),
        new BazookaBehavior(), new GumTrapBehavior(), new ParagliderBehavior(), new CloneBombBehavior());

    private static readonly IToolBehavior unlisted = new UnlistedToolBehavior();

    private readonly IToolBehavior[] byKind;
    private readonly IToolBehavior[] all;

    public ToolBehaviors(params IToolBehavior[] behaviors)
    {
        int size = 0;
        foreach (IToolBehavior b in behaviors)
        {
            if ((int)b.Kind < 0) throw new ArgumentException($"Tool behavior {b.GetType().Name} has no kind.");
            size = Math.Max(size, (int)b.Kind + 1);
        }
        byKind = new IToolBehavior[size];
        foreach (IToolBehavior b in behaviors)
        {
            int i = (int)b.Kind;
            if (byKind[i] != null) throw new ArgumentException($"Duplicate tool behavior for {b.Kind}.");
            byKind[i] = b;
        }
        all = (IToolBehavior[])behaviors.Clone();
    }

    public IReadOnlyList<IToolBehavior> All => all;

    public bool Has(ToolKind kind)
    {
        int i = (int)kind;
        return i >= 0 && i < byKind.Length && byKind[i] != null;
    }

    // 표에 없는 번호는 기본 동작(예전 switch의 default 갈래와 같다).
    public IToolBehavior For(ToolKind kind) => Has(kind) ? byKind[(int)kind] : unlisted;
}
