using System;

// 1a단계 임시 처리기: 예전 EscapeAuthority.Handle의 switch 한 갈래를 그대로 감싼다(동작 변화 없음).
// 1b(판 흐름 12종)·1c(아이템 19종)에서 EscapeRequestHandler를 상속한 진짜 처리기로 하나씩 바꿀 자리다.
public sealed class LegacyRequestHandler : IEscapeRequestHandler
{
    private readonly Func<EscapeRequest, bool> apply;

    public LegacyRequestHandler(EscapeOp op, bool needsTrustedPosition, Func<EscapeRequest, bool> apply)
    {
        Op = op;
        NeedsTrustedPosition = needsTrustedPosition;
        this.apply = apply ?? throw new ArgumentNullException(nameof(apply));
    }

    public EscapeOp Op { get; }
    public bool NeedsTrustedPosition { get; }

    public bool Handle(in EscapeRequest request) => apply(request);
}
