// RaiseEvent 코드. 여러 도메인이 공유하므로 Core/에 둔다(research.md §7).
public static class NetEventCodes
{
    // 1(PaintStroke, 물풍선 전신 칠하기)은 몸 색칠 캔버스와 함께 없앴다(Request1009Plan.md §47 CL4). 비워 둔다.
    public const byte ClaimMonster = 2; // GameRule.md §2.1 — 가마솥 진입, 괴물 자원 신청
    // 3(ClearColor, 손 색칠 지우기)·4(FillAll)는 없앴다(Request1009Plan.md §38). 옛 빌드와 혼동하지 않도록 비워 둔다.
    public const byte StartGameRequest = 5; // Bug-fix-plan.md §33 — 호스트가 진행 권한을 가진 방장에게 판 시작을 요청
    public const byte DoorStateRequest = 6; // GameLobbyScene.md §14 — 상호작용한 클라이언트가 방장에게 문 상태 변경을 요청
    public const byte EscapeRequest = 7; // EscapePlan.md §5.2 — 상자·줍기·떨어뜨리기·설치·훔치기·로켓·탈출·도구 요청(EscapeOp)
    public const byte EscapeNotice = 8;  // 방장이 모두에게 보내는 알림(EscapeNoticeKind) — 스파이 잡힘, 로켓에 끼움 등
    public const byte ToolHit = 9;       // 방장이 승인한 도구 명중 — 맞은 사람 본인이 기절·떨어뜨리기·색칠을 처리한다
    public const byte RoomSettingsRequest = 10; // research.md R5-22 — 호스트가 방장에게 방 설정(인원·제한시간·타임어택) 변경을 요청
    public const byte KickRequest = 11; // Request1009Plan.md §19.6 — 호스트가 방장에게 대기실 강퇴를 요청(내용: 대상 액터 번호)
    public const byte Kicked = 12;      // 방장이 강퇴 대상에게만 보낸다(내용: 대상 액터 번호) — 받은 사람은 방을 나간다
    public const byte ProjectileSpawn = 15; // Request1009Plan.md §70.3 — 방장이 승인한 투척물 출발(번호·아이템·주인·시작점·속도·시각·색·던진 사람 번호)
    public const byte VoiceClip = 14; // Request1009Plan.md §25.3 Q6 — 대기실에서 녹음한 목소리 조각(대기실에서 미리 조각으로, 보낸 사람 본인 것 — §72 E2)
    public const byte ClaimResult = 16; // Request1009Plan.md §71 L1 — 방장이 가마솥 신청자에게만 보내는 결과(ClaimOutcome)
    public const byte EntityRpc = 17; // Request1009Plan.md §115 S4a — 예전 PhotonView.RPC 자리(개체 번호·동작 번호·보낸 시각·인자, NetRpc)
    public const byte EntitySync = 18; // Request1009Plan.md §115 S4b — 캐릭터 위치·상태 묶음(NetSyncLoop, 바이너리·Unreliable — NetEventListener로 받지 않는다)
    public const byte EntitySpawn = 19;   // Request1009Plan.md §115 S4c — 개체 생성(번호·주인·프리팹·위치·회전·씬, NetSpawner — 예전 PhotonNetwork.Instantiate)
    public const byte EntityDespawn = 20; // Request1009Plan.md §115 S4c — 개체 삭제(번호, 주인·방장만 — 예전 PhotonNetwork.Destroy)
    public const byte ReturnToLobbyRequest = 22; // Request1127 6부 G9 — 결과 화면에서 방 주인(또는 카운트다운이 끝난 사람)이 진행 방장에게 대기실 이동을 요청(내용: 카운트다운 끝 bool)
    public const byte ArrivalHint = 21; // Request1127 5부 — 참가자끼리 직접 보내는 "나 이 씬에 들어왔다"(씬 이름만, 화면 표시 전용 — 권한 판단에 쓰지 않는다)
    // 13(LobbyDoorState, 괴물 대기실 대기 중 문 공유)은 대기를 없애며 지웠다(§38). 비워 둔다.
    // 199는 감싸는 층(Request1009Plan.md §115)의 Photon 봉투 번호(PhotonBackend.EnvelopeCode)다. 쓰지 않는다. 200 이상은 PUN 내부용.
}
