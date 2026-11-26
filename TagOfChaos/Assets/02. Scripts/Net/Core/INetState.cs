using System;
using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 방·플레이어 공유 값 묶음(§115.4.5). Photon Hashtable 자리 — 키는 언제나 문자열(NetKeys), 값은 NetObjectCodec이 다루는 기본 타입이거나
    // 중첩 NetProps(예: 문 상태표). 값이 null이면 "그 키를 지운다"는 뜻이다(Photon과 같은 규칙).
    public sealed class NetProps : Dictionary<string, object>
    {
        public NetProps() : base(StringComparer.Ordinal) { }

        public NetProps(IReadOnlyDictionary<string, object> source) : base(StringComparer.Ordinal)
        {
            if (source == null) return;
            foreach (KeyValuePair<string, object> kv in source) this[kv.Key] = kv.Value;
        }

        // 다른 묶음을 덮어 붙인 새 묶음(예전 Hashtable.Merged 자리)
        public NetProps Merged(IReadOnlyDictionary<string, object> other)
        {
            var result = new NetProps(this);
            if (other != null)
                foreach (KeyValuePair<string, object> kv in other) result[kv.Key] = kv.Value;
            return result;
        }
    }

    // 방·플레이어 공유 상태(§115.4.5). Photon은 서버가 들고 있는 방 속성(PhotonState), Steam·Local은 방장이 복제하는 저장소(ReplicatedState).
    // 게임 코드는 어느 쪽인지 모른다(다형성). 읽기는 즉시, 바뀜 알림(RoomChanged·PlayerChanged)은 다음 Tick 이후에 온다(Photon의 서버 응답과 같은 비동기).
    public interface INetState
    {
        bool TryGetRoom(string key, out object value);
        bool TryGetPlayer(PlayerId player, string key, out object value);

        // 지금 값 전체의 사본(방장이 된 순간의 기댓값 기록·판 초기화처럼 키를 모두 훑어야 할 때만 — 자주 부르지 않는다)
        NetProps RoomSnapshot();
        NetProps PlayerSnapshot(PlayerId player);

        // 방 값은 방장이, 플레이어 값은 방장(방장 키)·본인(본인 키)이 쓴다. 누가 무엇을 쓸 수 있는지는 Policy가 정한다.
        void SetRoom(NetProps values);
        void SetPlayer(PlayerId player, NetProps values);

        // 방을 나갈 때 내 값이 다음 방으로 따라가지 않게 지운다(Photon은 LocalPlayer 속성을 다음 방에 다시 보낸다).
        void ForgetLocal(string key);

        event Action<IReadOnlyDictionary<string, object>> RoomChanged;
        event Action<PlayerId, IReadOnlyDictionary<string, object>> PlayerChanged;

        IStateWritePolicy Policy { get; set; }
    }

    // 쓰기 권한 규칙(게임이 NetKeys 표로 채운다). 방장이 받은 쓰기 요청을 이걸로 거른다 — 클라이언트는 방장 키를 쓸 수 없다.
    public interface IStateWritePolicy
    {
        bool CanWriteRoom(PlayerId writer, PlayerId host, string key);
        bool CanWritePlayer(PlayerId writer, PlayerId host, PlayerId target, string key);
    }

    // 매 Tick 할 일이 있는 부품(백엔드가 돌려 준다)
    public interface INetTickable
    {
        void Tick();
    }
}
