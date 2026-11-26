namespace TagOfChaos.Networking
{
    // 공용 시각(초)(§115.4.6). Photon: PhotonNetwork.Time, Steam: 방장 기준으로 맞춘 시계.
    public interface INetClock
    {
        double Time { get; }

        // 밀리초 정수(지금의 ServerTimestamp 자리). 넘치면 돌아간다 — 차이는 unchecked로 계산한다.
        int Stamp { get; }

        // 보낸 쪽이 찍은 Stamp가 지금부터 몇 초 전인지(음수 = 시계 차이로 앞선 값)
        float AgeOf(int stamp);

        // 첫 맞춤이 끝났는지(Steam). 끝나기 전에는 판을 시작하지 않는다.
        bool Synced { get; }
    }
}
