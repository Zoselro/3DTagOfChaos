// 요청별 처리기 계약(AgentPlan.md 4.1, 1a단계). EscapeAuthority는 EscapeOp로 처리기를 고르기만 하고, 처리기가 판정·적용한다.
// 처리기는 방장에서만 돈다. 네트워크 형식(EscapeOp 번호·EscapeRequest)은 바꾸지 않는다.
public interface IEscapeRequestHandler
{
    EscapeOp Op { get; }
    bool NeedsTrustedPosition { get; }      // 방금 불가능한 이동을 한 사람의 요청을 막을지(예전 EscapeAuthority.NeedsTrustedPosition 표)
    bool Handle(in EscapeRequest request);  // true = 상태가 바뀌었다(라우터가 Commit)
}

// 사람별 값(쿨타임·연타 간격 등)을 가진 처리기. 나간 사람·방장 교체 때 비운다.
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
    protected virtual bool RequiresActiveEscaper => true; // 괴물 전용 요청은 false로 바꾼다

    public bool Handle(in EscapeRequest request)
    {
        if (RequiresActiveEscaper && !Host.IsActiveEscaper(request.Sender)) return false;
        return Validate(request) && Apply(request);
    }

    protected virtual bool Validate(in EscapeRequest request) => true;
    protected abstract bool Apply(in EscapeRequest request);
}
