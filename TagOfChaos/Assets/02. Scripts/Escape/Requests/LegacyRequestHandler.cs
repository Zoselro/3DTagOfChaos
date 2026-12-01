using System;

// 1a단계 임시 처리기: 예전 EscapeAuthority.Handle의 switch 한 갈래를 그대로 감싼다(동작 변화 없음).
// 1b(판 흐름 12종)·1c(아이템 19종)에서 EscapeRequestHandler를 상속한 진짜 처리기로 하나씩 바꿀 자리다.
// 10.2 ③ 1 정리 뒤 등록하는 곳이 없다. EscapeItemHandlerTests가 형식을 참조해 남겨 두었다 — 그 참조를 지운 뒤 파일과 .meta를 지운다.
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
