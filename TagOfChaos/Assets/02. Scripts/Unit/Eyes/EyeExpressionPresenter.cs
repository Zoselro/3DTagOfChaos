using System.Collections.Generic;
using TagOfChaos.Networking;
using UnityEngine;

// 쿠키 한 명의 눈 표정(Request1202Plan.md 8.1 E2·E4·E6·E11, 8.2 "경계").
// 상태(EyeExpressionState, 공유 값) → 그림(EyeExpressionView)의 한 방향. 꾸밈 정보라 방장 판정이 없다 —
// 본인은 고른 표정을 바로 보이고 공유 값으로 쓰며, 남은 공유 값의 바뀜 알림만 받아 같은 계산을 한다.
// HideOrSeekPlayer가 붙인다. 눈 그림은 모델이 바뀔 때마다 CharacterModelSwap이 새로 만들어 Bind로 넘긴다.
[DisallowMultipleComponent]
public class EyeExpressionPresenter : MonoBehaviour
{
    private readonly EyeExpressionState state = new EyeExpressionState();
    private NetEntity entity;
    private EyeExpressionView view;
    private bool searched;
    private bool ticking; // 표정이 아직 바뀔 수 있는 동안만(5초 만료 전·시계가 앞선 값) 매 프레임 본다

    public EyeExpressionState State => state;
    public EyeExpressionSetSO Set => View != null ? view.Set : null;

    private EyeExpressionView View
    {
        get
        {
            if (view == null && !searched)
            {
                searched = true; // 모델이 바뀌면 Bind가 다시 알려 준다 — 매 프레임 찾지 않는다
                view = GetComponentInChildren<EyeExpressionView>(true);
            }
            return view;
        }
    }

    public void Init(NetEntity owner)
    {
        entity = owner;
        ReadShared();
    }

    // CharacterModelSwap이 모델을 바꾼 뒤(눈이 없으면 null).
    public void Bind(EyeExpressionView eyes)
    {
        view = eyes;
        searched = true;
        Refresh();
    }

    private void OnEnable()
    {
        Net.State.PlayerChanged += OnPlayerStateChanged;
        ReadShared();
    }

    private void OnDisable()
    {
        Net.State.PlayerChanged -= OnPlayerStateChanged;
    }

    // 본인이 고른다(EmoteWheelInput). 쿨다운 중이면 false.
    public bool PickLocal(int expression)
    {
        if (!state.TryPick(expression, Net.Clock.Stamp)) return false;
        NetEyeExpression.WriteNow(expression);
        Refresh();
        return true;
    }

    private PlayerId OwnerId => entity != null ? Net.Session.FromSlot(entity.OwnerActorNr) : PlayerId.None;

    private void OnPlayerStateChanged(PlayerId player, IReadOnlyDictionary<string, object> changed)
    {
        if (!NetEyeExpression.Changed(changed) || player != OwnerId) return;
        ReadShared();
    }

    // 늦게 들어온 사람·새로 만든 캐릭터는 공유 값의 고른 시각으로 남은 시간만 본다(E6).
    private void ReadShared()
    {
        if (entity == null || !Net.Session.InRoom) return;
        bool found = NetEyeExpression.TryRead(OwnerId, out int expression, out int at);
        state.ApplyShared(found, expression, at, entity.IsMine);
        Refresh();
    }

    private void Update()
    {
        if (ticking) Refresh();
    }

    private void Refresh()
    {
        int now = Net.Clock.Stamp;
        ticking = state.Expression != NetEyeExpression.Default && EyeExpressionState.Age(now, state.At) < EyeExpressionState.HoldSeconds;
        EyeExpressionView eyes = View;
        if (eyes != null) eyes.Show(state.ExpressionAt(now));
    }
}
