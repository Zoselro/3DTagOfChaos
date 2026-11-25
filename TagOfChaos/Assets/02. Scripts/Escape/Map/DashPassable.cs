using UnityEngine;

// Request1009Plan.md §106 D1 — 술래 돌진이 뚫고 지나가는 작은 소품의 표시(데이터 없음). 소품 뿌리(프리팹 단위)와 사탕 숲 수풀 묶음(COL_Decor)에
// 편집기 도구(DashPassableMarker)가 붙인다. 평소 걷기·쿠키·아이템·카메라에는 아무 영향이 없고, 돌진 중인 술래 본인 화면에서만 충돌을 끈다.
[DisallowMultipleComponent]
public sealed class DashPassable : MonoBehaviour
{
}
