// 표정 바퀴 화면이 지금 고른 칸을 알려 주는 창구(Request1202Plan.md 8.2 "경계"). 화면(ui)은 이것만 구현해 EmoteWheelInput.RegisterPicker로 건다.
// 돌려주는 값은 NetEyeExpression 번호(0 기본 · 1 화남 · 2 슬픔 · 3 웃음). 등록된 것이 없으면 기본(0)이다.
public interface IEmoteWheelPicker
{
    int CurrentPick();
}
