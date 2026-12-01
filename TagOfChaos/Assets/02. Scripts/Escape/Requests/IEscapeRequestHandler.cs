// 요청별 처리기 계약(AgentPlan.md 4.1, 1a단계). EscapeAuthority는 EscapeOp로 처리기를 고르기만 하고, 처리기가 판정·적용한다.
// 처리기는 방장에서만 돈다. 네트워크 형식(EscapeOp 번호·EscapeRequest)은 바꾸지 않는다.
public interface IEscapeRequestHandler
{
    EscapeOp Op { get; }
    bool NeedsTrustedPosition { get; }      // 방금 불가능한 이동을 한 사람의 요청을 막을지(예전 EscapeAuthority.NeedsTrustedPosition 표)
    bool Handle(in EscapeRequest request);  // true = 상태가 바뀌었다(라우터가 Commit)
}

// 사람별 값(쿨타임·연타 간격 등)을 가진 처리기. 나간 사람만 비운다(OnPlayerLeft, AgentPlan.md 10.1 0b) — 잡힘·방장 교체 때는 그대로.
// ForgetAll은 지금 부르는 곳이 없다(판을 통째로 비울 때를 위한 자리).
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
