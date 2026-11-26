using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace TagOfChaos.Networking
{
    // Photon 방식의 공유 상태(§115.4.5): Photon 서버가 들고 있는 방·플레이어 속성을 그대로 쓴다 — 늦게 들어온 사람·방장 교체를 서버가
    // 맡아 주므로 지금과 동작이 같다. Photon Hashtable은 이 파일 안에서만 쓰고, 밖으로는 NetProps(문자열 키)만 내보낸다.
    // 방장 키를 남이 바꾸는 조작은 게임 쪽 RoomPropertyGuard가 되돌린다(Photon 서버는 누구의 쓰기든 받으므로).
    internal sealed class PhotonState : INetState
    {
        public event Action<IReadOnlyDictionary<string, object>> RoomChanged;
        public event Action<PlayerId, IReadOnlyDictionary<string, object>> PlayerChanged;

        public IStateWritePolicy Policy { get; set; }

        public bool TryGetRoom(string key, out object value)
        {
            value = null;
            Room room = PhotonNetwork.CurrentRoom;
            if (room == null || key == null || room.CustomProperties == null || !room.CustomProperties.TryGetValue(key, out object raw)) return false;
            value = FromPhoton(raw);
            return true;
        }

        public bool TryGetPlayer(PlayerId player, string key, out object value)
        {
            value = null;
            Player p = Find(player);
            if (p == null || key == null || p.CustomProperties == null || !p.CustomProperties.TryGetValue(key, out object raw)) return false;
            value = FromPhoton(raw);
            return true;
        }

        public NetProps RoomSnapshot()
        {
            Room room = PhotonNetwork.CurrentRoom;
            return room != null ? FromTable(room.CustomProperties) : new NetProps();
        }

        public NetProps PlayerSnapshot(PlayerId player)
        {
            Player p = Find(player);
            return p != null ? FromTable(p.CustomProperties) : new NetProps();
        }

        public void SetRoom(NetProps values)
        {
            Room room = PhotonNetwork.CurrentRoom;
            if (room == null || values == null || values.Count == 0) return;
            room.SetCustomProperties(ToPhoton(values));
        }

        public void SetPlayer(PlayerId player, NetProps values)
        {
            Player p = Find(player);
            if (p == null || values == null || values.Count == 0) return;
            p.SetCustomProperties(ToPhoton(values));
        }

        public void ForgetLocal(string key)
        {
            Player me = PhotonNetwork.LocalPlayer;
            if (me != null && key != null) me.CustomProperties.Remove(key);
        }

        // PhotonBackend가 PUN 콜백을 넘겨준다. Photon 기본 속성(바이트 키, 예: 최대 인원)만 바뀌어도 알린다 — 대기실 문구가 이걸 보고 다시 그린다.
        internal void OnRoomPropertiesUpdate(Hashtable changed) => RoomChanged?.Invoke(FromTable(changed));

        internal void OnPlayerPropertiesUpdate(Player target, Hashtable changed)
        {
            if (target == null) return;
            PlayerChanged?.Invoke(new PlayerId((ulong)target.ActorNumber), FromTable(changed));
        }

        private static Player Find(PlayerId player)
        {
            // 방에 들어가기 전에는 내 번호가 없다(None) — 그때 쓰는 값은 내 플레이어에 둔다(Photon은 다음 방에 들어갈 때 보낸다)
            if (!player.IsValid) return PhotonNetwork.InRoom ? null : PhotonNetwork.LocalPlayer;
            Room room = PhotonNetwork.CurrentRoom;
            if (room != null && player.IsValid) return room.GetPlayer(unchecked((int)player.Raw));
            // 방 밖(대기 화면)에서도 내 속성은 읽고 쓸 수 있다 — Photon은 다음 방에 들어갈 때 보낸다
            Player me = PhotonNetwork.LocalPlayer;
            return me != null && player.IsValid && me.ActorNumber == unchecked((int)player.Raw) ? me : null;
        }

        // ---------------- 변환(중첩 표 포함) ----------------

        internal static Hashtable ToPhoton(NetProps values)
        {
            var table = new Hashtable();
            foreach (KeyValuePair<string, object> kv in values) table[kv.Key] = ToPhotonValue(kv.Value);
            return table;
        }

        private static object ToPhotonValue(object value) => value is NetProps nested ? ToPhoton(nested) : value;

        private static object FromPhoton(object raw) => raw is Hashtable table ? FromTable(table) : raw;

        private static NetProps FromTable(Hashtable table)
        {
            var props = new NetProps();
            if (table == null) return props;
            foreach (System.Collections.DictionaryEntry e in table)
                if (e.Key is string key) props[key] = FromPhoton(e.Value);
            return props;
        }
    }
}
