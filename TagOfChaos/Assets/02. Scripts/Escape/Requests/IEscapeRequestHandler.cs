// 요청별 처리기 계약(AgentPlan.md 4.1, 1a단계). EscapeAuthority는 EscapeOp로 처리기를 고르기만 하고, 처리기가 판정·적용한다.
// 처리기는 방장에서만 돈다. 네트워크 형식(EscapeOp 번호·EscapeRequest)은 바꾸지 않는다.
public interface IEscapeRequestHandler
{
    EscapeOp Op { get; }
    bool NeedsTrustedPosition { get; }      // 방금 불가능한 이동을 한 사람의 요청을 막을지(예전 EscapeAuthority.NeedsTrustedPosition 표)
    bool Handle(in EscapeRequest request);  // true = 상태가 바뀌었다(라우터가 Commit)
}

// 사람별 값(쿨타임·연타 간격 등)을 가진 처리기. 1단계에서는 원본 동작 유지를 위해 부르지 않는다(AgentPlan 10.1 0b 정정) —
// 원본은 사람별 표를 한 번도 비우지 않았다. Forget·ForgetAll은 나중 단계를 위한 자리.
public interface IPlayerScoped
{
    void Forget(int actor);
    void ForgetAll();
}

// 공통 흐름은 부모가 고정한다: 자격 확인 → 검증 → 적용. 하위는 검증·적용만 쓴다(템플릿 메서드).
// 1a단계에서는 아직 이 부모를 쓰는 처리기가 없다 — 1b(판 흐름)·1c(아이템)에서 진짜 처리기가 상속한다.
public abstract class EscapeRequestHandler : IEscapeRequestHandler
{
    protected EscapeRequestHandler(IEscapeHost host) { Host = host; }

    protected IEscapeHost Host { get; }
    protected EscapeStateWriter Writer => Host.Writer;   // 상태 쓰기 창구(AgentPlan.md 4.3)

    public abstract EscapeOp Op { get; }
    public virtual bool NeedsTrustedPosition => true;
    // 기본은 검사하지 않는다(AgentPlan.md 10.1 0a). 예전에 메서드 맨 앞에서 IsActiveEscaper를 보던 처리기만 true로 재정의한다
    // (PickUp·ToolUse·HatFly·HatEscape·CageMash·CarriageBoard·CannonBoard·SkyCannonBoard·GlideOpen 등). 검사 순서가 바뀌면 거절 알림·로그가 달라질 수 있다.
    protected virtual bool RequiresActiveEscaper => false;

    public bool Handle(in EscapeRequest request)
    {
        if (RequiresActiveEscaper && !Host.IsActiveEscaper(request.Sender)) return false;
        return Validate(request) && Apply(request);
    }

    protected virtual bool Validate(in EscapeRequest request) => true;
    protected abstract bool Apply(in EscapeRequest request);
}

// 방장이 승인한 던지기·도구 사용(ProjectileSpawn·ToolHit)을 모든 화면에서 받아 쿨타임을 적는 처리기(§72 E5).
// EscapeAuthority.NoteApprovedUse가 Register 때 모은 이 처리기들에 넘긴다 — 라우터가 구체 처리기 형을 알지 않게 한다.
public interface IApprovedUseListener
{
    void NoteApprovedUse(int actor, ItemSO item);
}
