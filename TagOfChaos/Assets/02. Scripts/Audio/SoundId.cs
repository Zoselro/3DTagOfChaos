// 효과음 ID(SoundPlan.md §3.2). 값은 SO에 숫자로 저장되므로 묶음마다 백 단위 구간을 두고, 새 소리는 구간 끝에 덧붙인다
// (기존 값을 바꾸거나 중간에 끼우지 않는다). 새 소리 = 항목 추가 + Tools/TagOfChaos/Audio/Build Catalogs(파일 이름 = ID).
// 은퇴한 번호(다시 쓰지 않는다 — 옛 저장값과 섞이지 않게, Request1009Plan.md §47 CL2): 111(UiSlotSelect), 114(UiChat), 300, 301, 302, 303, 305, 403(MonsterDeparted), 506(BoardHop), 507(BoardSuck), 700(CakeRumble), 702(CakeBurst), 703(CakeRocketRise), 704(CakeIgnite), 705(CakeLaunch), 710(CoasterBulbOn), 711(CoasterSparks), 713(CoasterLapBar), 714(CoasterDepart), 720(OvenGears), 721(OvenPiston), 722(OvenDoorRoll), 723(OvenFlash), 724(OvenBroken), 730(TrainPuff), 731(TrainWhistle), 732(TrainChug), 733(TrainTunnel), 740(AltarHum), 741(AltarGlow), 744(PortalClose), 745(LanternFlicker).
public enum SoundId
{
    None = 0,

    // UI(2D)
    UiHover = 100,
    UiClick = 101,
    UiConfirm = 102,
    UiCancel = 103,
    UiStart = 104,
    UiError = 105,
    UiOpen = 106,
    UiClose = 107,
    UiSaved = 108,
    UiTick = 109,
    UiTickFinal = 110,
    UiToastInfo = 112,
    UiToastAlert = 113,
    UiRoleCardAppear = 115, // Request1127 10부 시작할 때 역할 카드 뒷면이 나타남(사용자 효과음)
    UiRoleCardSpy = 116,    // 카드가 스파이 앞면으로 뒤집힘
    UiRoleCardRunner = 117, // 카드가 러너(도망자) 앞면으로 뒤집힘

    // 캐릭터(3D)
    CookieStep = 200,
    CookieJump = 201,
    CookieLand = 202,
    CookieDodge = 203,
    CookieGrab = 204,
    CookieRelease = 205,
    MonsterStep = 207,
    MonsterDash = 208,
    MonsterGrab = 209,
    MonsterSquash = 210,
    CookieCrumble = 211,
    MonsterAimLock = 212,
    StunStars = 213,
    Respawn = 214,
    DoorOpen = 216,
    DoorClose = 217,
    CookieBreath = 218, // 스태미나가 바닥났을 때 숨차는 소리(Request1009Plan.md §46.3)
    Cough = 219,        // 수색 폭탄 연기에 걸린 사람의 콜록콜록(§68 GP5)
    GiantStep = 220,    // 거대 괴물(마녀가 소환한 괴물) 발걸음 — 술래 MonsterStep과 분리(Plan.md/SfxReplacePlan.md)
    GiantRoar = 227,    // Request1127 14부 Q5~Q7: 거대 괴물이 마법진에서 나온 뒤 포효(5.4초, 모두에게 같은 크기 2D)
    GiantAttack = 221,  // 거대 괴물 밟기: 공격 소리 + 발이 닿는 순간의 쿵(SfxReplacePlan.md Q1 ②)
    CoughCookie = 222,    // §109 C1 캐릭터별 기침(수색 폭탄) — 기본 쿠키
    CoughMacaron = 223,   // 마카롱 할아버지
    CoughMontBlanc = 224, // 몽블랑 백작
    CoughAde = 225,       // 에이드 공주
    CoughBungeo = 226,    // 붕어빵 소년

    // UI(2D, 본인)
    UiReset = 304,

    // 대기실
    CauldronBubble = 400,
    CauldronSplash = 401,

    // 탈출 모드
    ChestOpen = 500,
    ChestRespawn = 501,
    ItemPickup = 502,
    ItemDrop = 503,
    DeviceInsert = 504,
    DeviceComplete = 505,
    RocketInsert = 508,
    RocketHatch = 509,
    RocketIgnite = 510,
    RocketLiftoff = 511,
    WitchAppear = 512,
    WitchSlam = 513,
    HeartBeat = 514,
    EscapeSuccessSelf = 515,
    WitchStep = 516,     // 마녀 발걸음(Request1009Plan.md §23.5 X4)
    WitchShatter = 517,  // 내리칠 때 맵이 무너지는 소리(§23.5 X7)
    SirenAlarm = 518,    // 사이렌 함정: 철창에 갇힌 건물에서 울리는 두 음 사이렌(한 바퀴 1.4 s, 반복 재생 — §68 GP5)
    ChestRefill = 519,   // §90 C8 상자가 다시 채워짐(쿠키·스파이 2D 짧은 차임)
    ClosetRattle = 520,  // §90 T2 술래 벽장 문 덜컹덜컹(나무 문 2초, 3D — 방 안에서 들림)
    GliderOpen = 521,    // §90 P5 패러글라이더 펼침(천 펄럭)
    HeliHatRotor = 522,  // 헬리콥터 모자 비행 중 프로펠러(반복 — 본인 2D, 다른 사람 3D, SfxReplacePlan.md)
    ColaCannonFire = 523,// 콜라 대포 발사(예전 FlashBang + BalloonSplash 대신)
    SkyCannonFire = 524, // Heaven Of Bakery 하늘 대포 발사(예전 FlashBang + BalloonSplash 대신)
    WitchCloseUp = 525,  // 마녀 얼굴 클로즈업에 다가가 닿는 순간(사용자 효과음 2026-11-26). 등장(WitchAppear) = 내 시점 → 마녀로 카메라 이동 소리
    MonsterWarpKnock = 526,  // Request1202 #25: monster warp arrival, knocking on a wooden door three times (3D)
    BazookaChargeBeep = 527, // Request1202 #27: monster bazooka 2.0 s target warning beeps before firing (one-shot clip, 3D)
    BazookaChargeHold = 528, // Request1202 9.4: held long beep after the warning until fire or cancel (seamless 0.5 s loop of the final beep, 3D)

    // 도구
    StunAimHum = 600,
    StunFire = 601,
    StunHit = 602,
    BalloonThrow = 603,
    BalloonSplash = 604,
    RemovedHammerSwing = 605, // Request1202 P2 #22: toy hammer removed — do not reuse this number (saved in SoundCatalog entries)
    RemovedHammerBonk = 606,  // Request1202 P2 #22: toy hammer removed — do not reuse this number
    FlashBang = 607,  // 섬광탄 터지는 '펑' — 모두가 3D로 듣는다(§68 GP2)
    FlashRing = 608,  // 섬광 맞은 사람 본인에게만 '삐~' 귀울림(2D, §68 GP2)
    // GlovePunch = 609, // 권투 글러브가 맞았을 때 '퍽'(§68 GP3)
    BazookaFire = 610,    // §90 B3 바주카포 발사(쉭 + 쿵)
    BazookaExplode = 611, // §90 B3 로켓 폭발(멀리까지 3D)
    GumSplat = 612,       // §90 G6 껌 수류탄 터짐 '철퍽'
    GumStick = 613,       // §90 G6 술래 발에 껌이 붙음 '쩍'
    GumBurst = 614,
    StunShock = 615,      // §99.8 스턴건에 맞아 감전 '지지지직'(사용자가 준 소리, 3초)       // 껌 수류탄 터짐(슬라임 캐릭터 '철퍽' GumSplat과 분리 — SfxReplacePlan.md)

    // 맵 연출(3D)
    CakeCrack = 701,
    CoasterStartup = 712,
    CoasterRoll = 715,   // 롤러코스터 열차가 달리는 소리(반복, 속도에 따라 크기 — Request1009Plan.md §31)
    CoasterChain = 716,  // 체인/부스터 구간 딸각딸각(반복)
    CoasterWhoosh = 717, // 빠른 내리막 바람(한 번)
    VikingCreak = 725,  // 바이킹이 끝에서 돌아설 때 나무·쇠 삐걱(한 번, 변형 3 — Request1009Plan.md §36)
    VikingWhoosh = 726, // 바이킹이 가장 아래를 지날 때 바람(한 번)
    VikingHum = 727,    // 바이킹 축·모터 소리(반복, 흔들림 크기에 따라)
    VikingBell = 728,   // 바이킹 출발 종(한 번)
    PortalOpen = 742,
    PortalFlash = 743,
    BreakWood = 750,        // 부서짐 — 나무·판자(§82 Q3)
    BreakMetal = 751,       // 부서짐 — 얇은 껍데기·기계
    BreakCandy = 752,       // 부서짐 — 사탕·과자·돌 덩어리·가는 물체
    BreakTent = 753,        // 부서짐 — 천·텐트
    CollapseBuilding = 754, // 건물·계단·술래방 붕괴(3.6 s)
    CrumbleBody = 755,
    RainbowSlamRoar = 757,   // §110 W 마지막 내려찍기를 시작할 때 술래 포효(사용자가 고른 소리의 앞 3.3초)
    RainbowChestBreak = 758, // §110 W 무지개 상자가 부서짐(같은 소리의 뒤 3.3초)
    RainbowSlamHit = 759,    // §110 W 1·2번째 내려찍기가 상자에 닿음 — 술래 공격소리의 '쿵'(3.85~5.15초)
    MonsterRoomCollapse = 756, // 거대 괴물이 나오며 술래방이 무너짐 — 맵 전체 2D(Request1009Plan §99.7, 클립은 CollapseBuilding과 같음)      // 마녀가 내리칠 때 쿠키·괴물 몸이 부스러짐

    // 환경음(반복)
    AmbCandyForest = 800,
    AmbGingerbread = 801,
    AmbFactory = 802,
    AmbCarnival = 803,
    AmbBakery = 804,
    CarouselSpin = 805,   // 저주받은 놀이공원 회전목마(오르간 왈츠 + 도는 기계)
    AmbCave = 806,        // 진저브레드 지하 유적: 바람 + 가끔 떨어지는 물방울(AmbientZone, 2D)
    FountainWater = 807,  // 놀이공원 분수: 떨어지는 물줄기 + 물 튀는 소리(분수마다 AmbientEmitter, 가까이서만, §39 F3)
    AmbBakeryHell = 808,  // HeavenOfBakery 지옥판 바탕음(타 버린 빵집, E 단조) — AmbBakery와 지옥 정도에 따라 점점 섞인다(Request1202Plan §10)
}

// 배경음·스팅어·징글 ID(SoundPlan.md §3.1). 규칙은 SoundId와 같다.
// 은퇴한 번호(다시 쓰지 않는다, §47 CL2): 11(CandyForestHunt), 13(GingerbreadHunt), 15(FactoryHunt), 17(CarnivalHunt), 19(BakeryHunt), 20(TimeAttack).
public enum MusicId
{
    None = 0,

    // 반복 곡
    Lobby = 1,
    GameLobby = 2,
    MonsterWait = 3,
    Result = 4,          // 판이 끝난 뒤 결과 화면(징글 뒤, Request1009Plan.md §20.1 Result_A)
    CandyForestPrepare = 10,
    GingerbreadPrepare = 12,
    FactoryPrepare = 14,
    CarnivalPrepare = 16,
    BakeryPrepare = 18,
    BakeryHellRock = 21,  // §99.3 HeavenOfBakery가 완전한 지옥이 되면(BakeryPrepare 락 리메이크 D, 작게) — 19·20은 다시 쓰지 않는 번호

    // 스팅어(한 번, 배경음을 잠시 낮춘다)
    StMonsterReveal = 100,
    StMonsterArrive = 101,
    StDeviceComplete = 102,
    StSpyLaunch = 103,
    StWitchAppear = 104,

    // 결과 징글
    JgEscapeSuccess = 200,
    JgEscapeFail = 201,
    JgMonsterWin = 202,
}
