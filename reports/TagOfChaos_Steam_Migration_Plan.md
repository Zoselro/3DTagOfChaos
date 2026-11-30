
## §115 감싸는 층(Net) + Steam 이전 계획 — 실제 코드 기준·객체지향 4특성·Photon↔Steam 스위치(2026-11-26) — 📝 계획(구현은 사용자 지시가 있을 때)

> 배경: 사용자 요청 "감싸는 층 + Steam으로 이전하기 위한 계획을 짜줘 — 소스 파일을 읽고 실제 코드 베이스 기반으로, 객체지향 4가지 특성을 지켜서, 코드 스니펫 포함, 스위치(Photon ↔ Steam)를 고려하여".
> 근거: `Assets/02. Scripts` 전체(2026-11-26 사본) 정독 + Blender 저장소 `reports/TagOfChaos_OOP_Steam_Review.md` + §72(네트워크 전수 조사)·§72.14(Dedicated Server 대비 철회)·§108(시계 어긋남 보정)·§114(습관 7가지)·§114.1(스위치 메모).
> **이 절은 계획만이다.** 코드는 사용자가 "해줘"라고 지시한 단계부터 한다(§114 적용 범위와 같음). 단계마다 계획 확인 → 승인 → 구현 순서를 지킨다.

### §115.0 한눈에

- **목표**: 게임 로직이 `Photon.*`를 직접 부르지 않게 만들고(감싸는 층 `Net`), 그 아래에 `PhotonBackend`·`SteamBackend`를 끼워 **실행 옵션 하나로 고르게** 한다. 출시 빌드는 Steam만 들어간다.
- **안 바뀌는 것**: 방장 권위 구조(요청 → 방장 판정 → 상태 기록), `EscapeState` 형식(v15)·`EscapeAuthority` 규칙, 결정적 시간 함수(`DecoyRoute`·`GiantState.Sample`·`BallisticSim`·`WitchTimeline`), `SkewCorrectedClock`(§108), 요청 번호·확인·재전송(§72 E3), 방장 정책(괴물은 방장이 되지 않음).
- **바뀌는 것**: 시계·방장 여부·메시지·방 상태 저장소·캐릭터 생성·위치 동기화·로비·방장 이전·음성의 **전송 방법**.
- **핵심 전략**: S0~S2(감싸기·저장소)는 **Photon 위에서 먼저 완성**한다. Photon으로 지금처럼 플레이되는지 확인한 뒤 S3에서 Steam 구현을 붙인다. 그래서 중간에 멈춰도 게임은 계속 동작하고, 스위치로 두 방식을 같은 빌드에서 비교할 수 있다.
- **예상 기간**: S0~S4 약 2.5~3주, 전체(S0~S7) 4~8주(멀티 PC·계정 시험 포함).

### §115.1 지금 코드의 네트워크 경로(코드 사용처, 주석 제외)

| 종류 | 지금 코드(대표 위치) | 사용 수 / 파일 수 | 새 자리(§115.4) |
|---|---|---|---|
| 공용 시계 | `PhotonNetwork.Time`·`ServerTimestamp` — `NetAuthority.Time/Stamp/AgeOf`가 일부만 감쌈 | 110 / 42 | `Net.Clock` (`INetClock`) |
| 방장 여부·교체 | `PhotonNetwork.IsMasterClient`·`OnMasterClientSwitched`·`MasterClientPolicy.SetMasterClient` | 102 / 36 | `Net.Session.IsHost`·`HostChanged`·`IHostPolicy` |
| 방 속성(방장 기록) | `AuthorityProps.SetRoom` — `EscapeState`(4~5 KB 통째)·`Giant`·`GD`(파괴)·`DR_`(AI 경로)·괴물/스파이 배정·결과 등 | 64 / 34 | `Net.State` (`INetState`, 방장이 복제) |
| 플레이어 속성 | 방장 기록: `HitCount`·`CatchCount`·`DeathCause` / 본인 기록: `SkinIndex`·`SelectedSlot`·`HasVoice`·`LoadedScene` | 57 / 27 | `Net.State`의 플레이어 칸(쓰는 사람 규칙 그대로) |
| 이벤트 | `RaiseEvent` + `IOnEventCallback`(7개 파일: `EscapeManager`·`VoiceStore`·`InteractableDoor`·`Cauldron`·`MonsterAssignmentAuthority`·`GameLobbyController`·`RoomPropertyGuard`) · 코드 표 `NetEventCodes` | 42 / 12 | `Net.Messages` (`INetMessenger` + `MessageRouter`) |
| RPC | `HideOrSeekPlayer` 7개(잡기·놓기·거절·잡기 판정·버둥·풀려나기) · `MonsterController` 4개(SlamStart·Dash 3종) · `GameManager.LogMsg` | 26 / 6 | 개체 메시지(`EntityMessage`) |
| 위치 동기화 | `OnPhotonSerializeView` — `HideOrSeekPlayer:798`·`MonsterController`·`PositionHistory`, `NetworkTransformSync<TState>`(PhotonStream) | 66 / 23 | `NetEntity` + `NetSyncLoop` + `NetWriter` |
| 개체 번호 | `PhotonView.ViewID`(들고 있는 쿠키 번호 등) | 49 / 15 | `NetObjectId` |
| 생성 | `PhotonNetwork.Instantiate` — `PlayerSpawner:80`·`MonsterJoinController:36` 등 | 4 / 3 | `Net.Spawner` (`INetSpawner`) |
| 씬 전환 | `PunSceneLoad.LoadLevel`·`AutomaticallySyncScene`·`RoomSceneFollower`·`RoomSceneTransition`·`IsMessageQueueRunning` | 21 / 11 | `ISceneSync` + 메시지 보류 큐 |
| 방 찾기·만들기 | `LobbyController`(ConnectUsingSettings·CreateRoom·JoinOrCreate·JoinRandom·JoinRoom·LeaveRoom)·`RoomSettingsAuthority`·`RegionMove` | 55 / 18 | `Net.Lobby` (`ILobbyService`) |
| 음성 | `VoiceChat`(Photon Voice, 대기실 전용) · `VoiceStore`(녹음기 아이템, 이벤트 8000 B 조각) | 1 + 1 | `IVoiceService` / 메시지 |
| 방 속성 지킴이 | `RoomPropertyGuard`(방장 아닌 사람이 쓴 값 되돌림)·`AuthorityProps.Adopt`(1.5초 유예) | — | 새 저장소에서는 필요 없음(주석 처리) |

### §115.2 전체 구조

```
게임 코드(규칙·판정·화면: EscapeAuthority, EscapeManager, GiantBrain, DecoyBrain, HideOrSeekPlayer …)
   │  Net.Clock / Net.Session / Net.Messages / Net.State / Net.Spawner / Net.Lobby  ← 게임은 여기만 부른다
   ▼
 Net(정적 창구, 읽기 전용) ── NetBackendFactory(스위치: -net photon|steam, 에디터 기본값, 빌드 기본값)
   │
   ▼
 INetBackend = INetSession + INetClock + INetMessenger + ILobbyService (+ 기능 질의 NetCapabilities)
   │
 NetBackendBase(공통: 패킷 머리, 채널, 받은 메시지 분배, 씬 로드 중 보류, 자기 자신에게 보내기)
   ├─ PhotonBackend   (NET_PHOTON) : RaiseEvent(byte[]) · 방 속성(로비 표시용만) · PhotonNetwork.Time
   ├─ SteamBackend    (NET_STEAM)  : SteamMatchmaking 로비 · SteamNetworkingMessages(P2P, Valve 중계) · 자체 시계 맞춤
   └─ LocalBackend    (항상)       : 네트워크 없이 같은 프로세스 안에서 여러 가짜 플레이어 — 자동 시험용

 전송과 무관한 공통 부품(두 방식이 똑같이 쓴다)
   ├─ NetStateStore      : 방장 복제 상태 저장소(NetKeys.Scopes가 설계도) — 스냅숏 + 바뀐 칸 알림 + 판 번호
   ├─ MessageRouter      : 메시지 코드 → 처리기(IMessageHandler) — 지금의 OnEvent switch를 대체
   ├─ NetEntityRegistry  : NetObjectId ↔ 개체, 소유자 PlayerId — PhotonView 대체
   ├─ NetSyncLoop        : 내가 가진 개체들의 위치를 한 묶음으로 보냄(비신뢰 채널)
   ├─ HostMigration      : 방장이 바뀌면 가장 최신 상태를 모아 이어받기(Adopt)
   └─ SkewCorrectedClock : (§108 그대로) 보낸 사람 시계 어긋남 보정
```

**어셈블리 나누기(컴파일러가 규칙을 지키게)**: 지금 게임 스크립트는 asmdef 없이 `Assembly-CSharp`에 있다. 새로 만드는 네트워크 층만 asmdef로 나눈다.
- `TagOfChaos.Net` — 인터페이스·`PlayerId`·`NetWriter`·`NetStateStore`·`LocalBackend` (Photon·Steam 참조 없음)
- `TagOfChaos.Net.Photon` — `PhotonBackend` (`PhotonUnityNetworking`·`PhotonRealtime` 참조, Define Constraints `NET_PHOTON`)
- `TagOfChaos.Net.Steam` — `SteamBackend` (`com.rlabrecque.steamworks.net` 참조, Define Constraints `NET_STEAM`)
- 게임 코드에서 Photon을 다 걷어낸 뒤(S4 끝) "`02. Scripts`에 `using Photon` 0개" EditMode 시험을 켠다. 그 전까지는 허용 목록을 단계마다 줄인다.

### §115.3 객체지향 4특성을 어떻게 지키나

| 특성 | 적용 | 지금 코드 대비 좋아지는 점 |
|---|---|---|
| **캡슐화** | Photon·Steam 세부(Hashtable·Player·CSteamID·IntPtr 메시지 버퍼)는 각 Backend 안에만 있다. `Net`은 읽기 전용 속성만 노출(`private set`). `NetStateStore`는 쓰기 함수를 방장 전용 `IStateWriter`로만 준다 — 클라이언트는 `IStateReader`만 받는다. `PlayerId`·`NetObjectId`는 값을 숨긴 구조체 | 지금은 `PhotonNetwork.*` 정적 호출이 115개 파일에 퍼져 있고, 방 속성은 누구나 쓸 수 있어 `RoomPropertyGuard`로 뒤늦게 되돌린다 → **쓰기 자체가 불가능**해진다 |
| **추상화** | 역할별로 작은 인터페이스: `INetSession`(누가 있나·방장), `INetClock`(공용 시각), `INetMessenger`(보내기·받기), `INetState`(복제 상태), `INetSpawner`(생성), `ILobbyService`(방 찾기), `IVoiceService`(음성), `IHostPolicy`(방장 정책). 게임은 필요한 것만 받는다(인터페이스 분리) | `NetAuthority`가 시계·방장만 일부 감싸던 것을 전 영역으로 넓힌다 |
| **상속** | `NetBackendBase`(추상 클래스)가 공통 흐름(패킷 머리 쓰기·채널 고르기·분배·보류 큐·자기 자신 전달)을 갖고, 하위는 `SendRaw`·`PollRaw`·`Time` 같은 **전송 고유 부분만** 구현(템플릿 메서드). 메시지 구조체는 `INetMessage` 인터페이스 구현. 깊이는 1단으로 유지(지금 코드의 얕은 상속 원칙 그대로) | `NetworkTransformSync<TState>` → `PlayerNetworkSync`처럼 이미 쓰는 방식과 같다 |
| **다형성** | 같은 `INetBackend` 자리에 `PhotonBackend`/`SteamBackend`/`LocalBackend` — 스위치가 고른다. 메시지 처리는 `IMessageHandler` 등록(코드 → 처리기)으로 `OnEvent`의 긴 switch를 대체. 방식마다 다른 기능은 `NetCapabilities` 질의(예: 지역 이동은 Photon만)로 분기하고 `if (backend is PhotonBackend)` 같은 구체 타입 검사는 금지 | 지금 `EscapeManager.OnEvent`·`GameLobbyController.OnEvent` 등에 코드별 switch·타입 검사(`is object[]`)가 흩어져 있다 |

### §115.4 핵심 타입 설계(스니펫)

> 스니펫은 설계 확인용이다. 이름·세부는 구현 단계에서 확정한다. 주석만 한글, 식별자는 영어(Claude.md 규칙).

#### §115.4.1 플레이어·개체 번호 — `PlayerId`, `NetObjectId`

```csharp
// 플레이어 번호. Photon: ActorNumber, Steam: SteamID(64비트)를 같은 자리에 담는다.
// 게임 코드는 안의 값을 몰라도 된다(같은지 비교·딕셔너리 키·직렬화만 한다).
public readonly struct PlayerId : System.IEquatable<PlayerId>
{
    private readonly ulong value;
    public static readonly PlayerId None = default;

    internal PlayerId(ulong value) { this.value = value; }      // 백엔드만 만든다
    internal ulong Raw => value;

    public bool IsValid => value != 0UL;
    public bool Equals(PlayerId other) => value == other.value;
    public override bool Equals(object obj) => obj is PlayerId p && Equals(p);
    public override int GetHashCode() => value.GetHashCode();
    public static bool operator ==(PlayerId a, PlayerId b) => a.value == b.value;
    public static bool operator !=(PlayerId a, PlayerId b) => a.value != b.value;
    public void Write(NetWriter w) => w.WriteULong(value);
    public static PlayerId Read(NetReader r) => new PlayerId(r.ReadULong());
    public override string ToString() => value.ToString();
}

// 방 안에서만 쓰는 짧은 번호(상태·요청에 많이 들어가므로 1바이트). 방장이 들어온 순서대로 나눠 준다.
// EscapeState·EscapeRequest의 int Sender/Repairer 자리는 지금처럼 int로 두고 이 번호를 넣는다 → 상태 형식을 거의 안 바꾼다.
public readonly struct PlayerSlot { public readonly byte Value; public PlayerSlot(byte v) { Value = v; } }

// PhotonView.ViewID 대체 — 방장이 나눠 주는 개체 번호
public readonly struct NetObjectId : System.IEquatable<NetObjectId>
{
    public readonly int Value;
    public NetObjectId(int value) { Value = value; }
    public bool IsValid => Value > 0;
    public bool Equals(NetObjectId o) => Value == o.Value;
    public override int GetHashCode() => Value;
}
```

- **상태에 SteamID(8바이트)를 그대로 넣지 않는다.** `EscapeState`의 `int` 플레이어 칸(Repairer·Holder·Sender 등)에는 `PlayerSlot`(1~255)을 넣고, `PlayerSlot ↔ PlayerId` 표는 `NetStateStore`의 세션 칸(`Lifetime.Session`)에 방장이 기록한다. Photon에서는 지금처럼 ActorNumber를 그대로 써도 되므로(작은 수) **Photon 쪽은 상태 형식이 안 바뀐다.**

#### §115.4.2 역할별 인터페이스

```csharp
// 누가 방에 있나·누가 방장인가
public interface INetSession
{
    bool InRoom { get; }
    PlayerId Local { get; }
    PlayerId Host { get; }
    bool IsHost { get; }
    IReadOnlyList<PlayerId> Players { get; }
    NetCapabilities Capabilities { get; }
    event System.Action<PlayerId> PlayerJoined;
    event System.Action<PlayerId> PlayerLeft;
    event System.Action<PlayerId, PlayerId> HostChanged;   // (이전, 새)
    bool RequestHostTransfer(PlayerId to);                // 방장만 성공(Photon: SetMasterClient, Steam: SetLobbyOwner)
}

// 공용 시각(방장 기준 초). Photon: PhotonNetwork.Time, Steam: 자체 맞춤(§115.4.6)
public interface INetClock
{
    double Time { get; }
    int Stamp { get; }                                    // 밀리초 정수(지금의 ServerTimestamp 자리)
    float AgeOf(int stamp);
    bool Synced { get; }                                  // Steam: 첫 맞춤 전에는 false → 게임 시작을 기다린다
}

// 보내기·받기. 데이터는 언제나 byte[](또는 NetWriter) — Photon 타입이 밖으로 나가지 않는다.
public interface INetMessenger
{
    void Send(NetTarget to, byte code, NetWriter payload, NetChannel channel);
    void Register(byte code, IMessageHandler handler);
    void Unregister(byte code, IMessageHandler handler);
}

public enum NetChannel : byte { Reliable = 0, Unreliable = 1, Voice = 2 }

// 받는 쪽 — 지금의 ReceiverGroup/TargetActors를 하나로
public readonly struct NetTarget
{
    public enum Kind : byte { Host, All, Others, Player }
    public readonly Kind To;
    public readonly PlayerId Player;
    private NetTarget(Kind k, PlayerId p) { To = k; Player = p; }
    public static readonly NetTarget Host = new NetTarget(Kind.Host, default);
    public static readonly NetTarget All = new NetTarget(Kind.All, default);
    public static readonly NetTarget Others = new NetTarget(Kind.Others, default);
    public static NetTarget Only(PlayerId p) => new NetTarget(Kind.Player, p);
}

// 방 찾기·만들기·로비 표시 데이터(작고 드물게 바뀌는 값만: 방 이름·인원·맵·버전·방식 표식)
public interface ILobbyService
{
    void Connect();
    void CreateRoom(RoomSpec spec);
    void JoinRoom(string roomKey);
    void QuickJoin();
    void LeaveRoom();
    void SetLobbyValue(string key, string value);          // 방장만
    string GetLobbyValue(string key);
    event System.Action<IReadOnlyList<RoomListing>> RoomListUpdated;
    event System.Action Joined;
    event System.Action<string> JoinFailed;
}

// 방식 하나 = 위 넷을 모두 가진 것
public interface INetBackend : INetSession, INetClock, INetMessenger, ILobbyService, System.IDisposable
{
    string Name { get; }                                   // "photon" | "steam" | "local"
    void Tick();                                           // 매 프레임 받은 메시지 꺼내기
}

[System.Flags]
public enum NetCapabilities
{
    None = 0,
    RegionSelect = 1 << 0,       // Photon만: 지역 고르기·RegionMove
    FriendInvite = 1 << 1,       // Steam만: 친구 초대·오버레이
    MultiWindowSameAccount = 1 << 2, // Photon·Local: 한 PC 창 여러 개 시험
}
```

#### §115.4.3 공통 부모 — `NetBackendBase`(템플릿 메서드)

```csharp
// 두 방식이 같은 흐름을 쓰게 하는 부모. 하위는 '실제로 보내기/꺼내기'만 구현한다.
public abstract class NetBackendBase : INetMessenger
{
    private readonly MessageRouter router = new MessageRouter();
    private readonly Queue<Inbound> held = new Queue<Inbound>();     // 씬 로드 중 보류(지금의 IsMessageQueueRunning=false 자리)
    private readonly NetWriter scratch = new NetWriter(1024);       // 패킷 머리 + 본문을 담는 재사용 버퍼(할당 줄이기)
    public bool Holding { get; set; }

    public void Register(byte code, IMessageHandler h) => router.Add(code, h);
    public void Unregister(byte code, IMessageHandler h) => router.Remove(code, h);

    public void Send(NetTarget to, byte code, NetWriter payload, NetChannel channel)
    {
        scratch.Reset();
        scratch.WriteByte(code);
        scratch.WriteBytes(payload.Buffer, 0, payload.Length);
        bool toSelf = to.To == NetTarget.Kind.All || (to.To == NetTarget.Kind.Host && IsHostSelf) || (to.To == NetTarget.Kind.Player && to.Player == LocalId);
        if (toSelf) Dispatch(LocalId, scratch.Buffer, scratch.Length);  // Photon의 ReceiverGroup.All처럼 자기 자신에게도
        if (!(to.To == NetTarget.Kind.Player && to.Player == LocalId) && !(to.To == NetTarget.Kind.Host && IsHostSelf))
            SendRaw(to, scratch.Buffer, scratch.Length, channel);
    }

    // 하위가 받은 패킷을 넘겨준다
    protected void OnRaw(PlayerId from, byte[] data, int length)
    {
        if (Holding) { held.Enqueue(new Inbound(from, data, length)); return; }
        Dispatch(from, data, length);
    }

    public void ReleaseHeld() { Holding = false; while (held.Count > 0) { Inbound m = held.Dequeue(); Dispatch(m.From, m.Data, m.Length); } }

    private void Dispatch(PlayerId from, byte[] data, int length)
    {
        var reader = new NetReader(data, 1, length - 1);
        router.Dispatch(data[0], new MessageContext(from, from == HostId), reader);
    }

    // ---- 하위가 채우는 부분(전송 고유) ----
    protected abstract PlayerId LocalId { get; }
    protected abstract PlayerId HostId { get; }
    private bool IsHostSelf => LocalId == HostId;
    protected abstract void SendRaw(NetTarget to, byte[] data, int length, NetChannel channel);
    protected abstract void PollRaw();   // Tick에서 부른다
}
```

- `MessageContext.FromHost`는 **전송 계층이 확인한 보낸 사람**으로 만든다(Photon: 서버가 찍은 `EventData.Sender`, Steam: Steam이 인증한 `SteamNetworkingIdentity`). 지금의 `SentByMaster(e)` 검사가 그대로 옮겨 간다 → 보안 수준(§111·N-xx)이 낮아지지 않는다.

#### §115.4.4 메시지 — `NetWriter`/`NetReader`, `INetMessage`, 처리기 등록

```csharp
// 할당 없는 바이트 쓰기(재사용). 지금 EscapeState.Encode가 쓰는 BinaryWriter 방식과 같은 순서 규칙.
public sealed class NetWriter
{
    private byte[] buffer; private int length;
    public NetWriter(int capacity) { buffer = new byte[capacity]; }
    public byte[] Buffer => buffer; public int Length => length;
    public void Reset() => length = 0;
    public void WriteByte(byte v) { Ensure(1); buffer[length++] = v; }
    public void WriteInt(int v) { Ensure(4); buffer[length++] = (byte)v; buffer[length++] = (byte)(v >> 8); buffer[length++] = (byte)(v >> 16); buffer[length++] = (byte)(v >> 24); }
    public void WriteULong(ulong v) { WriteInt((int)v); WriteInt((int)(v >> 32)); }
    public void WriteFloat(float v) => WriteInt(System.BitConverter.SingleToInt32Bits(v));
    public void WriteDouble(double v) => WriteULong((ulong)System.BitConverter.DoubleToInt64Bits(v));
    public void WriteVector3(Vector3 v) { WriteFloat(v.x); WriteFloat(v.y); WriteFloat(v.z); }
    public void WriteBytes(byte[] src, int offset, int count) { Ensure(count); System.Buffer.BlockCopy(src, offset, buffer, length, count); length += count; }
    private void Ensure(int n) { if (length + n > buffer.Length) System.Array.Resize(ref buffer, System.Math.Max(buffer.Length * 2, length + n)); }
}

// 메시지 하나 = 코드 + 자기 직렬화. object[] 대신 타입이 있는 구조체.
public interface INetMessage
{
    byte Code { get; }
    void Write(NetWriter w);
    void Read(NetReader r);
}

public interface IMessageHandler { void Handle(in MessageContext ctx, NetReader body); }

// 형식이 정해진 처리기 — 읽기는 부모가, 판단은 하위가(템플릿 메서드)
public abstract class MessageHandler<T> : IMessageHandler where T : struct, INetMessage
{
    public void Handle(in MessageContext ctx, NetReader body)
    {
        T msg = default;
        msg.Read(body);
        if (Accept(ctx, msg)) On(ctx, msg);
    }
    protected virtual bool Accept(in MessageContext ctx, in T msg) => true;   // 예: 방장만 보낼 수 있는 알림이면 ctx.FromHost
    protected abstract void On(in MessageContext ctx, in T msg);
}
```

**지금 코드를 이렇게 옮긴다(예: `EscapeRequest`)** — `ToPayload()`/`TryParse(object, ...)` 자리:

```csharp
public partial struct EscapeRequest : INetMessage
{
    public byte Code => NetEventCodes.EscapeRequest;                // 번호표(NetEventCodes)는 그대로 쓴다
    public void Write(NetWriter w)
    {
        w.WriteByte((byte)Op); w.WriteInt(A); w.WriteInt(B); w.WriteVector3(Pos);
        int n = Targets == null ? 0 : Targets.Length; w.WriteByte((byte)n);
        for (int i = 0; i < n; i++) w.WriteInt(Targets[i]);
        w.WriteVector3(Dir); w.WriteInt(Stamp); w.WriteInt(Seq);
    }
    public void Read(NetReader r) { /* Write와 같은 순서 */ }
}

// EscapeManager.OnEvent의 case NetEventCodes.EscapeRequest 자리
sealed class EscapeRequestHandler : MessageHandler<EscapeRequest>
{
    private readonly EscapeManager manager;
    public EscapeRequestHandler(EscapeManager m) { manager = m; }
    protected override bool Accept(in MessageContext ctx, in EscapeRequest r) => Net.Session.IsHost;
    protected override void On(in MessageContext ctx, in EscapeRequest r)
    {
        EscapeRequest copy = r;
        copy.Sender = Net.Slots.Of(ctx.From);                       // 보낸 사람은 전송 계층 값으로 덮는다(위조 방지, 지금과 같음)
        manager.ReceiveRequest(copy);
    }
}
```

- `EscapeManager.Raise` → `Net.Messages.Send(NetTarget.Host, r.Code, writer, NetChannel.Reliable)`
- `EscapeNotice`(지금 `object[] { kind, string, ... }`, `"key|why"` 문자열 쪼개기)는 알림 종류별 구조체로 나눈다: `StolenNotice`·`RespawnedNotice`·`ThrowRejectedNotice`·`RequestAckNotice`. 문자열 파싱이 사라져 할당과 오류가 줄어든다.
- 코드 표: `NetEventCodes`의 번호(2·5~12·14~16, 은퇴 1·3·4·13)를 **그대로** 메시지 코드로 쓴다. 새 번호(예: 20 이후)는 `StateSnapshot`·`StateDelta`·`EntitySpawn`·`EntityDespawn`·`EntityMessage`·`TransformBatch`·`ClockPing`·`ClockPong`·`HostHandoff`.

#### §115.4.5 방장 복제 상태 저장소 — `NetStateStore`(방 속성 대체)

`NetKeys.Scopes`(Target Room/Player · Writer Master/Self · Lifetime Round/Session · 접두어 `DR_`)가 이미 **누가 쓰고 언제 지우는지**를 다 적어 둔 설계도다. 저장소는 이 표를 그대로 읽어 규칙을 강제한다.

```csharp
// 읽기만 하는 쪽(모든 PC)
public interface IStateReader
{
    int Revision { get; }
    bool TryGet(StateKey key, out byte[] value);
    bool TryGetPlayer(PlayerId p, StateKey key, out byte[] value);
    event System.Action<StateChange> Changed;                // 지금의 OnRoomPropertiesUpdate / OnPlayerPropertiesUpdate 자리
}

// 쓰는 쪽 — 방장에게만 주어진다(클라이언트는 이 인터페이스를 받을 방법이 없다)
public interface IStateWriter : IStateReader
{
    void Set(StateKey key, byte[] value);                    // Writer.Master 키만
    void SetPlayer(PlayerId p, StateKey key, byte[] value);
    void ResetRound();                                       // Lifetime.Round 키 일괄 삭제(RoundStateResetter 자리)
}

public sealed class NetStateStore : IStateWriter
{
    private readonly Dictionary<StateKey, byte[]> room = new Dictionary<StateKey, byte[]>();
    private readonly Dictionary<(PlayerId, StateKey), byte[]> players = new Dictionary<(PlayerId, StateKey), byte[]>();
    private readonly List<StateChange> dirty = new List<StateChange>();
    public int Revision { get; private set; }
    public event System.Action<StateChange> Changed;

    public void Set(StateKey key, byte[] value)
    {
        if (!Net.Session.IsHost || key.Scope.Writer != NetKeys.Writer.Master) { Debug.LogWarning($"[NetState] {key} rejected"); return; }
        room[key] = value;
        dirty.Add(StateChange.Room(key));
        Changed?.Invoke(StateChange.Room(key));             // 방장 자신도 바로 반영(지금 ApplyLocalState와 같은 역할)
    }

    // 한 프레임에 모인 변경을 한 번에 보낸다(지금 DecoyBrain.Flush처럼). 판 번호를 올려 순서·누락을 판단한다.
    public void FlushDelta()
    {
        if (dirty.Count == 0) return;
        Revision++;
        var w = NetWriterPool.Get();
        w.WriteInt(Revision);
        StateCodec.WriteChanges(w, dirty, room, players);
        Net.Messages.Send(NetTarget.Others, NetEventCodes.StateDelta, w, NetChannel.Reliable);
        dirty.Clear();
    }

    // 늦게 들어온 사람(지금은 Photon 서버가 방 속성을 대신 들고 있다가 준다 → 이제는 방장이 직접 준다, 습관 7)
    public void SendSnapshot(PlayerId to) { /* 전체 + Revision을 NetTarget.Only(to)로 */ }

    // 본인 쓰기 키(SkinIndex·SelectedSlot·HasVoice·LoadedScene)는 본인이 방장에게 요청 → 방장이 '보낸 사람 == 주인'만 받아 복제
    public void ApplySelfWrite(in MessageContext ctx, StateKey key, byte[] value)
    {
        if (key.Scope.Writer != NetKeys.Writer.Self) return;
        players[(ctx.From, key)] = value;
        dirty.Add(StateChange.Player(ctx.From, key));
    }
    // … TryGet / ResetRound / ApplySnapshot / ApplyDelta(받는 쪽) 생략
}
```

- **`AuthorityProps.SetRoom(new Hashtable{...})` → `Net.State.Writer.Set(NetKeys.EscapeStateKey, bytes)`** 로 1:1 교체된다. 호출부 64곳의 모양이 거의 같아 기계적으로 바꿀 수 있다.
- **`EscapeAuthority.Commit`** 은 이렇게 된다(규칙 코드는 그대로):

```csharp
public void Commit()
{
    if (State == null || !Net.Session.InRoom) return;
    State.Revision++;
    Net.State.Writer.Set(NetKeys.EscapeStateKey, State.Encode());   // 지금: AuthorityProps.SetRoom(new Hashtable { { NetKeys.EscapeState, State.Encode() } })
    manager.ApplyLocalState(State.Clone());
}
```

- **크기 문제(습관 6)**: 지금 `EscapeState`는 바뀔 때마다 4~5 KB 통째다. Photon에서는 서버가 받아서 나눠 주므로 방장 업로드가 1번이지만, **Steam P2P에서는 방장이 인원수만큼 직접 보낸다**(예: 9명 × 5 KB × 초당 5번 ≈ 225 KB/s 업로드). 그래서 S2를 둘로 나눈다.
  - S2a: 지금처럼 통째 스냅숏을 메시지로(동작 동일 확인용, Photon에서 먼저 검증)
  - S2b: `EscapeState`를 구역(Items·Buildings·Bombs·Players·Witch·Rainbow…)별 더러움 표시로 나눠 **바뀐 구역만** 보낸다. 받는 쪽은 `Revision`이 하나씩 이어지지 않으면 스냅숏을 다시 요청한다. `FormatVersion`은 16으로 올린다.
- `RoomPropertyGuard`·`AuthorityProps`의 되돌림·기대값 기억은 새 저장소에서 필요 없다(클라이언트가 쓸 수단이 없음) → Photon 방 속성을 안 쓰게 된 시점에 **주석 처리**(삭제하지 않음, 규칙).

#### §115.4.6 시계 — `INetClock` 두 구현

```csharp
// Photon: 지금과 똑같다
sealed class PhotonClock : INetClock
{
    public double Time => PhotonNetwork.Time;
    public int Stamp => PhotonNetwork.ServerTimestamp;
    public float AgeOf(int stamp) => unchecked(PhotonNetwork.ServerTimestamp - stamp) / 1000f;
    public bool Synced => PhotonNetwork.IsConnectedAndReady;
}

// Steam: 서버 시계가 없으므로 방장 시계를 기준으로 맞춘다(NTP 방식).
// 클라이언트가 1초마다 Ping(t0)을 보내고, 방장이 Pong(t0, hostTime)을 돌려준다.
// offset = hostTime + rtt/2 - t1. 최근 8개 중 rtt가 가장 작은 표본을 쓰고, 급하게 튀지 않게 천천히 따라간다.
sealed class HostReferenceClock : INetClock
{
    private readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
    private double offset; private int samples;
    private readonly RttWindow window = new RttWindow(8);
    private double Local => watch.Elapsed.TotalSeconds;

    public double Time => Local + offset;
    public int Stamp => (int)(long)(Time * 1000.0);
    public float AgeOf(int stamp) => unchecked(Stamp - stamp) / 1000f;
    public bool Synced => samples >= 3;

    public void OnPong(double t0, double hostTime)
    {
        double t1 = Local, rtt = t1 - t0;
        window.Add(rtt, hostTime + rtt * 0.5 - t1);
        double best = window.BestOffset();
        // 처음 3번은 바로 맞추고, 그다음은 한 번에 최대 5 ms만 움직인다(결정적 시간 함수가 튀지 않게)
        offset = samples < 3 ? best : offset + Mathf.Clamp((float)(best - offset), -0.005f, 0.005f);
        samples++;
    }
}
```

- 방장이 바뀌면 기준 시계가 바뀐다 → 새 방장은 **자기 `Time`을 이전 방장 기준 값 그대로 이어 쓴다**(자기 offset을 고정해 그 값이 새 기준이 됨). 그래서 `WitchTimeline`·`DecoyRoute` 같은 시각 기반 상태가 끊기지 않는다.
- `SkewCorrectedClock`(§108)은 "보낸 사람이 찍은 시각 – 받은 시각" 보정이라 전송과 무관 → 그대로 쓴다. 입력이 `PhotonNetwork.Time` → `Net.Clock.Time`으로만 바뀐다.
- `NetAuthority`(이미 있음)는 첫 단계에서 `Net`으로 넘겨주는 얇은 위임으로 바꾼다 → 기존 호출부는 그대로 동작.

#### §115.4.7 개체·생성·위치 동기화 — `NetEntity`, `INetSpawner`, `NetSyncLoop`

```csharp
// PhotonView 자리. 프리팹에 붙인다(PhotonView와 S4 동안 같이 있어도 된다).
[DisallowMultipleComponent]
public sealed class NetEntity : MonoBehaviour
{
    public NetObjectId Id { get; private set; }
    public PlayerId Owner { get; private set; }
    public bool IsMine => Owner == Net.Session.Local;
    private readonly List<INetSerializable> parts = new List<INetSerializable>();
    internal void Bind(NetObjectId id, PlayerId owner) { Id = id; Owner = owner; GetComponents(parts); }
    internal void WriteState(NetWriter w) { for (int i = 0; i < parts.Count; i++) parts[i].Write(w); }
    internal void ReadState(NetReader r) { for (int i = 0; i < parts.Count; i++) parts[i].Read(r); }
}

// OnPhotonSerializeView 자리. HideOrSeekPlayer·MonsterController·PositionHistory가 구현한다.
public interface INetSerializable { void Write(NetWriter w); void Read(NetReader r); }

public interface INetSpawner
{
    NetEntity Spawn(string prefabKey, Vector3 pos, Quaternion rot);   // 내 소유로 만들고 모두에게 알림
    void Despawn(NetEntity e);
    bool TryGet(NetObjectId id, out NetEntity e);
    NetEntity OfPlayer(PlayerId p);                                    // 지금 ViewID로 '그 사람 캐릭터'를 찾던 곳
}
```

- `NetworkTransformSync<TState>.Write(PhotonStream, …)` → `Write(NetWriter, …)`. 직렬화 순서(위치 → 회전 → 상태 int → `PlayerNetworkSync`의 캐리·들고 있는 쪽·춤·조준)는 그대로. **들고 있는 쪽 `carrierViewId`는 `NetObjectId`로 바뀐다.**
- `NetSyncLoop`는 초당 20번(지금 PUN `SerializationRate`와 맞춤) **내가 가진 개체 전부를 한 패킷으로** 비신뢰 채널에 보낸다. Photon에서도 이 경로를 쓰게 해(`RaiseEvent` 비신뢰) PhotonView 없이 두 방식이 같은 코드로 동작한다.
- 늦게 들어온 사람: Photon은 `Instantiate`를 서버가 기억했다가 준다 → 이제는 방장이 `EntitySpawn` 목록을 스냅숏으로 보낸다(§115.4.5 `SendSnapshot`과 같은 때).
- 생성 위치 3곳(`PlayerSpawner:80`·`MonsterJoinController:36` 등)만 바꾸면 된다(4 / 3).

#### §115.4.8 RPC 바꾸기 — 개체 메시지

```csharp
// [PunRPC] SlamStart(Vector3 stand, Vector3 target, float blend, bool finalBlow) 자리
public struct SlamStartMsg : INetMessage
{
    public NetObjectId Monster; public Vector3 Stand, Target; public float Blend; public bool FinalBlow;
    public byte Code => NetEventCodes.EntityMessage;
    public void Write(NetWriter w) { w.WriteInt(Monster.Value); w.WriteByte((byte)EntityOp.SlamStart); w.WriteVector3(Stand); w.WriteVector3(Target); w.WriteFloat(Blend); w.WriteByte(FinalBlow ? (byte)1 : (byte)0); }
    public void Read(NetReader r) { /* 같은 순서 */ }
}
```

- 개체 메시지는 `[NetObjectId][EntityOp][본문]` 한 형식이고, 받는 쪽 `EntityMessageHandler`가 `NetEntity`를 찾아 그 개체의 `IEntityMessageReceiver`(예: `MonsterController`)에 넘긴다 → **RPC 이름 문자열·리플렉션이 사라진다.**
- 대상: `HideOrSeekPlayer` 7개, `MonsterController` 4개, `GameManager.LogMsg` 1개(총 12개, 3개 파일). `PhotonMessageInfo.SentServerTime`을 쓰던 곳은 메시지 안에 `Net.Clock.Stamp`를 넣는다(이미 `DashIntent`의 `moveStartsAt`처럼 시각을 넣는 곳이 많다).

#### §115.4.9 방장 이전 — `HostMigration`, `IHostPolicy`

지금: Photon 서버가 방 속성을 들고 있어서 새 방장이 **가장 최신 상태**를 바로 받는다(`ApplyLocalState` → `authority.Adopt`, `AdoptDelay 0.5초`). Steam P2P에는 서버가 없다 → 클라이언트들이 가진 사본 중 가장 최신을 모은다.

```csharp
// 방장이 바뀌면(Photon: OnMasterClientSwitched, Steam: 로비 주인 변경) 모든 PC가 자기 사본 판 번호를 새 방장에게 알린다.
// 새 방장은 AdoptDelay(0.5초, 지금 값) 동안 모아 가장 높은 판 번호를 가진 사람에게 스냅숏을 받아 이어받는다.
public sealed class HostMigration
{
    private readonly NetStateStore store;
    private PlayerId bestFrom; private int bestRevision;

    public void OnHostChanged(PlayerId oldHost, PlayerId newHost)
    {
        if (newHost == Net.Session.Local) { bestFrom = Net.Session.Local; bestRevision = store.Revision; BeginCollect(); }
        else Net.Messages.Send(NetTarget.Only(newHost), NetEventCodes.HostHandoff, HandoffMsg.Report(store.Revision), NetChannel.Reliable);
    }
    public void OnReport(in MessageContext ctx, int revision)
    {
        if (revision > bestRevision) { bestRevision = revision; bestFrom = ctx.From; }
    }
    private void FinishCollect()
    {
        if (bestFrom != Net.Session.Local) RequestSnapshotFrom(bestFrom);   // 받은 뒤 Adopt
        else AdoptOwn();                                                    // EscapeAuthority.Adopt(state) — 지금 코드 그대로
    }
}

// 괴물은 방장이 되지 않는다(MasterClientPolicy "가장 먼저 들어온 괴물 아닌 사람") — 정책은 게임 층, 실행은 Net.Session
public interface IHostPolicy { PlayerId Choose(IReadOnlyList<PlayerId> players); }
```

- `MasterClientPolicy`는 `PhotonNetwork.SetMasterClient` → `Net.Session.RequestHostTransfer(policy.Choose(...))`로 바뀐다. Steam은 주인이 나가면 Steam이 아무나 새 주인으로 정한다 → 그 사람이 정책에 따라 `SetLobbyOwner`로 넘긴다(지금의 "되찾기"와 같은 동작).
- `MasterRequestResend`(새 방장에게 3초 안 요청 다시 보내기)는 `HostChanged` 이벤트만 바꿔 그대로 쓴다.

#### §115.4.10 스위치 — `Net`, `NetBackendFactory`

```csharp
// 게임이 부르는 유일한 창구. 접속 전에 한 번 정해지고, 판 도중에는 바뀌지 않는다.
public static class Net
{
    private static INetBackend backend;
    public static INetSession Session => backend;
    public static INetClock Clock => backend;
    public static INetMessenger Messages => backend;
    public static ILobbyService Lobby => backend;
    public static IStateReader State => store;                // 쓰기는 Net.StateWriter(방장일 때만 null 아님)
    public static IStateWriter StateWriter => backend != null && backend.IsHost ? store : null;
    public static INetSpawner Spawner { get; private set; }
    public static string Mode => backend?.Name ?? "none";
    private static NetStateStore store;

    public static void Init(INetBackend chosen)
    {
        if (backend != null) throw new System.InvalidOperationException("Net backend already selected");
        backend = chosen;
        store = new NetStateStore(chosen);
        Spawner = new NetSpawner(chosen, store);
    }
}

// 고르는 순서: 실행 옵션 > 에디터 설정 > 빌드 기본값. 빌드에 없는 방식은 고를 수 없다(컴파일 기호).
public static class NetBackendFactory
{
    public static INetBackend Create()
    {
        string mode = ReadArg("-net") ?? EditorDefault() ?? BuildDefault();
        switch (mode)
        {
#if NET_STEAM
            case "steam": return new SteamBackend();
#endif
#if NET_PHOTON
            case "photon": return new PhotonBackend();
#endif
            case "local": return new LocalBackend();
            default: Debug.LogError($"[Net] '{mode}' is not in this build"); return new LocalBackend();
        }
    }
    private static string BuildDefault() =>
#if NET_STEAM && !DEVELOPMENT_BUILD
        "steam";
#elif NET_PHOTON
        "photon";
#else
        "local";
#endif
    // ReadArg: System.Environment.GetCommandLineArgs()에서 "-net" 다음 값
    // EditorDefault: EditorPrefs "TagOfChaos.NetMode"(메뉴 TagOfChaos/Network/Photon|Steam|Local) — 빌드에서는 null
}
```

- **섞이지 않게**: 방을 만들 때 로비 값에 `net=photon|steam`, `proto=<NetProtocolVersion>`을 넣고, 방 목록은 자기 방식·같은 버전만 보인다(§72 V1 버전 확인과 합친다). Photon 방 목록에는 애초에 Photon 사람만, Steam 로비 검색에는 Steam 사람만 보이므로 표식은 이중 안전장치다.
- **빌드 구성**: 출시 = `NET_STEAM`만(Photon 폴더는 빌드에서 빠짐 → 용량·요금 0), 개발 = `NET_PHOTON;NET_STEAM`(둘 다, 옵션으로 고름), 에디터 = 둘 다.
- **스위치가 바꾸지 않는 것**: 게임 규칙·상태 형식·메시지 형식. 두 방식은 같은 `NetWriter` 바이트를 실어 나를 뿐이다.

#### §115.4.11 Steam 구현 개요 — `SteamBackend`

```csharp
#if NET_STEAM
using Steamworks;

public sealed class SteamBackend : NetBackendBase, INetBackend
{
    private CSteamID lobby;
    private readonly HostReferenceClock clock = new HostReferenceClock();
    private readonly System.IntPtr[] inbox = new System.IntPtr[64];
    private Callback<LobbyEnter_t> onEnter;
    private Callback<LobbyChatUpdate_t> onMembers;        // 들어옴·나감
    private Callback<LobbyDataUpdate_t> onData;           // 주인 변경 감지

    public string Name => "steam";
    public NetCapabilities Capabilities => NetCapabilities.FriendInvite;

    public SteamBackend()
    {
        // 출시 빌드: Steam으로 켜지 않았으면 Steam을 거쳐 다시 실행(SteamAPI.RestartAppIfNecessary). 개발 빌드는 steam_appid.txt(480)
        if (!SteamAPI.Init()) throw new System.InvalidOperationException("Steam is not running");
        SteamNetworkingUtils.InitRelayNetworkAccess();    // Valve 중계 미리 준비(IP 노출 없음)
        onEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
        onMembers = Callback<LobbyChatUpdate_t>.Create(OnMembersChanged);
        onData = Callback<LobbyDataUpdate_t>.Create(OnLobbyData);
    }

    protected override void SendRaw(NetTarget to, byte[] data, int length, NetChannel ch)
    {
        int flags = ch == NetChannel.Reliable ? Constants.k_nSteamNetworkingSend_Reliable : Constants.k_nSteamNetworkingSend_UnreliableNoDelay;
        // 받는 사람마다 SteamNetworkingMessages.SendMessageToUser(identity, ptr, length, flags, (int)ch) — 고정된 GCHandle로 복사 없이
    }

    protected override void PollRaw()
    {
        SteamAPI.RunCallbacks();
        for (int ch = 0; ch < 3; ch++)
        {
            int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(ch, inbox, inbox.Length);
            for (int i = 0; i < n; i++) { /* SteamNetworkingMessage_t 읽기 → OnRaw(from, bytes, size) → Release */ }
        }
    }

    public bool RequestHostTransfer(PlayerId to) => IsHost && SteamMatchmaking.SetLobbyOwner(lobby, new CSteamID(to.Raw));
    // CreateRoom: SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic 또는 FriendsOnly, maxMembers)
    // SetLobbyValue: SteamMatchmaking.SetLobbyData — 작고 드물게 바뀌는 값만(방 이름·맵·인원·net·proto)
    // 새 연결 수락: SteamNetworkingMessagesSessionRequest_t 콜백에서 같은 로비 멤버일 때만 AcceptSessionWithUser
}
#endif
```

- 라이브러리: **Steamworks.NET으로 확정**(§115.9 결정 1). 연결 없이 Steam ID로 보내는 `SteamNetworkingMessages`가 있어 방장 이전·위치 직접 전송 설계에 맞는다. Facepunch.Steamworks는 C# API가 더 편하지만 이 기능의 공개 래퍼가 없어(Sockets·옛 P2P만) 방장 이전 때 전원 재연결·위치를 방장이 중계해야 한다. 감싸는 층 덕분에 Steam 라이브러리를 직접 부르는 코드는 `SteamBackend` 몇 개 파일뿐이라 편의성 차이는 작다. 두 라이브러리를 섞어 쓰지 않는다(둘 다 Steam을 각자 초기화).
- Steam 제약(설계 반영): 로비 멤버 데이터는 **본인만** 쓸 수 있다(습관 1과 맞음), 로비 데이터는 크고 잦은 상태용이 아니다(상태는 메시지로, 로비에는 방 목록 표시값만), 한 계정 = 한 Steam 클라이언트(한 PC 창 여러 개 시험은 Photon/Local로).
- 정확한 한도(로비 데이터 값 크기·키 수, 메시지 최대 크기)는 S3 시작 때 Steamworks 문서로 확인해 표에 적는다(지금 적지 않는다 — 추측 금지).

### §115.5 단계별 작업(파일 기준)

| 단계 | 할 일 | 바뀌는 파일(대표) | 확인 방법 | 기간 |
|---|---|---|---|---|
| **S0 감싸는 층 뼈대** | `TagOfChaos.Net` asmdef, `PlayerId`·`NetObjectId`·`NetWriter/Reader`·인터페이스 6종·`NetBackendBase`·`MessageRouter`·`Net`·`NetBackendFactory`, `PhotonBackend`(지금 PUN 그대로 위임), `LocalBackend`. `NetAuthority`를 `Net` 위임으로 | 새 파일 ~15개, `Core/NetAuthority.cs` | 계약 시험(§115.6) `LocalBackend`·`PhotonBackend`(에디터 오프라인 모드) 통과, Play Mode 동작 변화 없음 | 3~4일 |
| **S1 단순 호출 바꾸기** | `PhotonNetwork.Time/ServerTimestamp`(110/42) → `Net.Clock`, `IsMasterClient`(102/36) → `Net.Session.IsHost`, `ActorNumber`/`LocalPlayer` → `Net.Session.Local`/`Net.Slots`, `RaiseEvent`+`OnEvent` 7개 파일 → 메시지 구조체 + 처리기(`EscapeRequest`·`EscapeNotice` 4종·`ToolHit`·`ProjectileSpawn`·`VoiceClip`·`ClaimMonster/Result`·`DoorStateRequest`·`StartGameRequest`·`RoomSettingsRequest`·`Kick/Kicked`) | `EscapeManager`·`EscapeAuthority`(1835·2307~2335)·`ProjectileSystem`(90·221)·`VoiceStore`(187)·`InteractableDoor`·`Cauldron`·`MonsterAssignmentAuthority`(87)·`GameLobbyController`·시간 쓰는 42개 파일 | EditMode 전체 + Photon 2창 Play Mode(던지기·도구·요청 재전송·방장 교체 E3/E4 시나리오) | 4~5일 |
| **S2a 상태 저장소(통째)** | `NetStateStore`·`StateKey`(`NetKeys.Scopes`에서 생성)·`StateCodec`·스냅숏(늦게 들어오기)·본인 쓰기 요청. `AuthorityProps.SetRoom/SetPlayer` 64+57곳 → `Net.StateWriter`, `OnRoomPropertiesUpdate`/`OnPlayerPropertiesUpdate` → `Net.State.Changed`. `RoundStateResetter` → `ResetRound`. `RoomPropertyGuard`·`AuthorityProps` 주석 처리 | `Core/AuthorityProps.cs`·`RoomState.cs`·`RoomPropertyGuard.cs`·`RoundStateResetter.cs`·`EscapeManager`(354~384)·`DecoyBrain`(598)·`GiantBrain`(587~607)·`DestructionNet`(79)·`GrabKillAuthority`(99·105)·`MonsterAssignmentAuthority`(141·163·180)·`RoomSceneFollower`(142) 등 34+27개 파일 | Photon으로 한 판 끝까지(스파이 탈출·마녀·거대 괴물·AI) + 중간 입장 + 방장 나가기. 결과가 이전과 같은지 로그 비교 | 4~5일 |
| **S2b 바뀐 구역만** | `EscapeState` 구역별 더러움 표시·부분 인코딩(`FormatVersion` 16), `DR_`/`Giant`/`GD`도 같은 방식, 판 번호 끊기면 스냅숏 재요청 | `Escape/EscapeState.cs`·`EscapeAuthority.Commit`·`StateCodec` | 방장 업로드 측정(목표: 지금 통째 대비 1/5 이하), 형식 시험 | 3~4일 |
| **S3 Steam 구현** | Steamworks.NET 패키지·`steam_appid.txt`(480)·`SteamBackend`(로비·메시지·세션 수락)·`HostReferenceClock`(Ping/Pong)·`ILobbyService` Steam 구현(목록·만들기·참가·친구 초대) | `TagOfChaos.Net.Steam` 새 파일, `Lobby/LobbyController.cs`(25곳 → `Net.Lobby`) | PC 2대·계정 2개로 로비 만들기·참가·메시지 왕복·시계 오차(목표 ±10 ms) | 4~6일 |
| **S4 개체·위치·RPC** | `NetEntity`·`NetSpawner`·`NetSyncLoop`·`EntityMessage`. `OnPhotonSerializeView` 3곳 → `INetSerializable`, RPC 12개 → 개체 메시지, `ViewID`(49/15) → `NetObjectId`, `Instantiate` 3곳 → `Net.Spawner`. 끝나면 프리팹에서 `PhotonView` 제거 | `Unit/HideOrSeekPlayer.cs`·`PlayerNetworkSync.cs`·`Core/NetworkTransformSync.cs`·`PositionHistory.cs`·`Monster/MonsterController.cs`·`GameManager/GameManager.cs`·`PlayerSpawner.cs`·`MonsterJoinController.cs`, 캐릭터 프리팹 | 두 방식 모두: 잡기·놓기·버둥·돌진·내려찍기·중간 입장한 사람 화면 | 4~5일 |
| **S5 방장 이전·씬** | `HostMigration`(판 번호 모으기)·`IHostPolicy`(`MasterClientPolicy` 이식)·`ISceneSync`(방장이 맵 기록 → 각자 로드 → `LoadedScene` 보고, 로드 중 메시지 보류)·`RegionMove`는 `Capabilities.RegionSelect`일 때만 | `Monster/MasterClientPolicy.cs`·`Core/MasterRequestResend.cs`·`PunSceneLoad.cs`·`RoomSceneFollower.cs`·`RoomSceneTransition.cs`·`Lobby/RegionMove.cs`·`GameStartAuthority.cs` | 판 도중 방장 강제 종료 ×10회(두 방식), 괴물이 방장 안 되는지, 상태 끊김 없음 | 3~5일 |
| **S6 음성·로비 UI** | `IVoiceService`: `PhotonVoiceService`(지금 `VoiceChat`, 개발 빌드) / `SteamVoiceService`(SteamUser 음성 녹음·압축 → `NetChannel.Voice`, 출시 빌드 — §115.9 결정 2). 지역 고르기 UI는 Photon일 때만, Steam은 친구 초대·오버레이 | `Core/VoiceChat.cs`·`Escape/VoiceStore.cs`·로비 UI | 대기실 음성·푸시투토크·녹음기 아이템 중 음소거 | 3~5일 |
| **S7 실전 시험·정리** | PC·계정 여러 대(최대 인원), 느린 방장 PC(§73·§105), 패킷 손실, 출시 빌드(`NET_STEAM`만) 크기·Photon 제외 확인, "`using Photon` 0개" 시험 켜기 | — | §115.6 전 항목 | 1~2주 |

- 각 단계 끝에 Photon으로 **지금과 같은 플레이**가 되는지 먼저 본다(S3 전까지는 Photon만으로 전부 확인 가능).
- 지금 단계별 계획 표의 숫자(사용 수/파일 수)는 2026-11-26 사본 기준이다. 착수 때 다시 센다(다른 세션 작업으로 바뀔 수 있음).

### §115.6 시험 계획

1. **계약 시험(같은 시험을 모든 방식에)** — `NetBackendContractTests`(추상) → `LocalBackendTests`·`PhotonBackendTests`(오프라인 모드)·`SteamBackendTests`(수동 실행 표시). 항목: 보낸 순서대로 도착(신뢰 채널), 자기 자신에게 보내기, `NetTarget` 4종, 보낸 사람 위조 불가, 씬 로드 중 보류 → 해제 시 순서 유지, `HostChanged` 한 번만, 늦게 들어온 사람이 스냅숏 받기.
2. **저장소 시험** — 방장 아닌 쪽 `Set` 거절, `Writer.Self` 키를 남이 쓰면 거절, `ResetRound`가 `Lifetime.Round`만 지움(`NetKeys.RoundRoomKeys`와 일치), 판 번호 끊김 → 스냅숏 재요청, S2b 부분 인코딩 = 통째 인코딩 결과 동일(무작위 상태 1000개).
3. **시계 시험** — `HostReferenceClock`에 가짜 지연(20~200 ms, 흔들림)을 넣어 오차 ±10 ms 안, 방장 교체 때 `Time`이 거꾸로 가지 않음.
4. **메시지 형식 시험** — 모든 `INetMessage`가 Write → Read 왕복 시 같은 값(지금 `EscapeState.Encode/Decode` 시험 방식).
5. **규칙 시험** — "`02. Scripts`(Net 폴더 제외)에 `Photon` 참조 수 ≤ 허용 목록" — 단계마다 목록을 줄이고 S7에서 0.
6. **Play Mode / 멀티** — 단계 표의 확인 방법. Photon은 한 PC 여러 창, Steam은 PC 2대 이상·계정 2개 이상(개발 중 AppID 480).

### §115.7 위험과 대응

| 위험 | 내용 | 대응 |
|---|---|---|
| 방장 PC 부담(§73·§105) | Steam P2P에서는 방장이 모두에게 직접 보낸다(Photon은 서버가 나눠 줌) | S2b 바뀐 구역만 보내기, 위치는 각자 소유자가 직접 보냄(방장을 거치지 않음), 방장 업로드 측정 로그 |
| 정보 노출(N-03) | 모든 클라이언트가 전체 상태 사본을 가진다(지금과 같음) | 지금과 수준 동일. 나중에 필요하면 저장소에서 "받는 사람별 가리기" 칸 추가 가능(구조상 방장이 보낼 때 고를 수 있게 됨 — 오히려 개선 여지) |
| 연결 모양 | 위치는 모두↔모두(메시), 상태·요청은 방장 중심(별) | 위치 패킷을 한 묶음으로, 인원 많을 때는 방장 중계로 바꿀 수 있게 `NetSyncLoop`에 경로 선택 칸 |
| 여러 씬에 흩어진 플레이어 | 준비 시간에 괴물은 대기실, 쿠키는 맵(§73) | 메시지에 씬 표식을 넣지 않고, 개체 메시지는 개체가 없으면 버림 + 상태는 씬과 무관하게 항상 받음(지금 방 속성과 같음) |
| 방장 이전 중 상태 손실 | 서버가 없어 마지막 변경이 일부에게만 갔을 수 있음 | §115.4.9 판 번호 모으기(가장 최신 채택), 요청 재전송(§72 E3) 유지 |
| 시계 | Steam에는 서버 시계가 없음 | `HostReferenceClock` + 시작 전 `Synced` 대기, 방장 교체 시 기준 이어 쓰기 |
| 음성 | Photon Voice를 Steam 빌드에서 못 씀 | 출시 빌드는 Steam 음성(무료, Valve 중계), 개발 빌드는 Photon Voice(§115.9 결정 2) |
| 한 PC 시험 불가(Steam) | 창마다 같은 계정 | Photon/Local로 대부분 시험, Steam은 실제 PC 2대 이상 |
| 작업 중 다른 기능 추가 | 이전 도중 새 코드가 Photon을 직접 부름 | §114 습관 7가지 + 규칙 시험(5번)으로 막음 |
| 큰 리팩터링 위험 | 34+27개 파일 상태 쓰기 교체 | 호출 모양이 같아 기계적 교체, 단계마다 Photon으로 지금과 같은지 확인 후 다음 단계 |

### §115.8 선택 사항(이 계획과 같이 하면 좋은 정리 — 필수 아님)

- **`EscapeAuthority.Handle`의 38개 `EscapeOp` switch → 처리기 등록**(`IEscapeOpHandler`, 다형성 개선). 네트워크 이전과는 독립이라 이전이 끝난 뒤 또는 사용자가 원할 때. 지금 바꾸면 이전 작업과 겹쳐 시험 범위가 커진다.
- **`ToolKind` switch 36곳 → 도구별 전략 객체**: 이전과 무관, 따로.
- **`EscapeManager` 정적 사용 45개 파일**: `Net`과 별개 문제(캡슐화), 따로.

### §115.9 결정 사항(2026-11-26 사용자 확정)

| # | 항목 | 결정 | 이유 |
|---|---|---|---|
| 1 | Steam 라이브러리 | **Steamworks.NET** (UPM: `com.rlabrecque.steamworks.net`) | `SteamNetworkingMessages`(연결 없이 Steam ID로 보내기)가 있어 방장 이전·위치 직접 전송 설계에 맞는다. Facepunch.Steamworks는 이 기능의 공개 래퍼가 없어 Sockets(전원이 방장에 연결) 방식이 되어 방장 이전 때 재연결·위치 중계가 필요하고 3~5일 더 든다. 편의성 차이는 `SteamBackend` 몇 개 파일에만 해당 |
| 2 | 음성 | **출시 빌드 = Steam 음성**(SteamUser 녹음·압축 → 우리 메시지 `NetChannel.Voice`), **개발 빌드 = Photon Voice**(지금 `VoiceChat`) | 비용 0 — Steam 음성·Valve 중계 무료, 개발용 Photon은 무료 20 CCU 안. Vivox는 무료 구간 이후 유료 가능성. `IVoiceService` 아래 두 구현을 스위치가 고른다. 3D 머리 위치 재생·누르고 말하기·녹음기 아이템 중 음소거는 그대로 옮긴다 |
| 3 | 개발 빌드의 Photon | **남긴다** — 개발 빌드 `NET_PHOTON;NET_STEAM`(`-net`으로 고름), 출시 빌드 `NET_STEAM`만 | 한 PC 여러 창 멀티 시험(Steam은 창마다 같은 계정이라 불가)·두 방식 비교·비상시 Photon 빌드 |
| 4 | 바뀐 부분만 보내기(S2b) 시점 | **S2a 바로 뒤, Steam 붙이기(S3) 전** | Steam P2P는 방장이 인원수만큼 직접 보내므로(예: 9명 × 5 KB × 초당 5번 ≈ 225 KB/s) 결국 필요할 가능성이 높다. Photon 위에서 먼저 끝내면 Steam 문제와 섞이지 않아 원인 찾기가 쉽다. S2a 때 Photon 한 판으로 "초당 변경 수 × 크기 × 인원"을 재서 기록한다 |

- 착수 순서: S0부터 차례로. **구현은 사용자가 지시할 때** 시작하고, 각 단계 시작 때 세부 계획을 다시 보여 주고 승인을 받은 뒤 진행한다.
