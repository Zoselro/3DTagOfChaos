using UnityEngine;

// 가파른 계단 경사판(보이지 않는 충돌판) 꼭대기에서 몸이 튀어 오르지 않게 한다(Request1009Plan.md §100.20).
// 캐릭터는 수평 속도만 직접 넣고 세로 속도는 물리에 맡긴다 — 52° 경사를 오르면 경사판이 몸을 위로 밀어 세로 속도가
// 수평 속도 × tan 52°(1.28배)만큼 쌓이고, 꼭대기에서 평평한 덱으로 넘어가는 순간 그 속도로 날아올랐다
// (쿠키 약 1 m, 빠른 술래는 5 m — 덱 난간 위에 올라앉았다, Play Mode 실측).
// 경사판 위쪽 끝(윗면 높이 − TopBand 위)에서 경사판을 떠나는 몸의 위로 향한 세로 속도를 0으로 만든다.
// 자기 화면에서 움직이는(kinematic이 아닌) 몸에만 적용되므로 네트워크 동기화는 필요 없다. ClimbableStairs(에디터)가 붙인다.
[RequireComponent(typeof(Collider))]
public class StairRampExit : MonoBehaviour
{
    public const float TopBand = 1.2f; // 경사판 윗끝에서 이만큼 아래까지를 '꼭대기'로 본다

    private Collider ramp;

    private void Awake() => ramp = GetComponent<Collider>();

    private void OnCollisionExit(Collision collision)
    {
        Rigidbody body = collision.rigidbody;
        if (body == null || body.isKinematic) return;
        if (!IsAtTop(body.position.y, ramp.bounds.max.y)) return;
        body.linearVelocity = WithoutRise(body.linearVelocity);
    }

    public static bool IsAtTop(float bodyY, float rampTopY) => bodyY > rampTopY - TopBand;

    public static Vector3 WithoutRise(Vector3 velocity) => velocity.y > 0f ? new Vector3(velocity.x, 0f, velocity.z) : velocity;
}
