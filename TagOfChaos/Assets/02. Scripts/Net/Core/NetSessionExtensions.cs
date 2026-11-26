namespace TagOfChaos.Networking
{
    // 상태·요청에 들어가는 정수 플레이어 번호(§115.4.1 PlayerSlot)를 꺼내는 지름길.
    // Photon에서는 ActorNumber 그대로라 기존 상태 형식(int Sender·Repairer 등)이 바뀌지 않는다.
    public static class NetSessionExtensions
    {
        // 지금 코드의 PhotonNetwork.LocalPlayer.ActorNumber 자리. 방 밖이면 -1(Photon과 같은 값 —
        // 0은 상태에서 "없음"을 뜻하는 칸이 많아 쓰지 않는다).
        public static int LocalSlot(this INetSession session)
        {
            PlayerId local = session.Local;
            return local.IsValid ? session.ToSlot(local) : -1;
        }

        // 지금 코드의 PhotonNetwork.CurrentRoom.MasterClientId 자리. 방장이 없으면 -1.
        public static int HostSlot(this INetSession session)
        {
            PlayerId host = session.Host;
            return host.IsValid ? session.ToSlot(host) : -1;
        }

        public static bool IsLocalSlot(this INetSession session, int slot) => slot > 0 && slot == session.LocalSlot();
    }
}
