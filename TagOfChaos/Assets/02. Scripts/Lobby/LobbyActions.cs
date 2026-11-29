using System;
using TagOfChaos.Networking;

// Request1127 16부: 대기실 아래 버튼 하나의 역할(추상화·다형성). 방장(호스트)은 "게임 시작", 그 밖의 사람은 "준비 ↔ 준비 완료".
// GameLobbyController는 지금 역할의 행동만 고르고 글자·눌림·모양은 이 클래스들이 정한다. 글자는 인스펙터 값을 받는다(코드에 한글 없음).
public abstract class LobbyAction
{
    public abstract string Label { get; }
    public abstract bool Interactable { get; }
    public abstract bool Highlighted { get; } // 보라 버튼(눌린·완료 상태)
    public abstract void Press();
}

// 방장: 시작 조건(정원·술래·도착·모두 준비)을 만족할 때만 눌린다
public sealed class StartGameAction : LobbyAction
{
    private readonly Func<string> label;
    private readonly Func<bool> canStart;
    private readonly Action start;

    public StartGameAction(Func<string> label, Func<bool> canStart, Action start)
    {
        this.label = label;
        this.canStart = canStart;
        this.start = start;
    }

    public override string Label => label();
    public override bool Interactable => canStart();
    public override bool Highlighted => true; // 예전과 같은 보라 시작 버튼
    public override void Press() { if (canStart()) start(); }
}

// 방장이 아닌 사람: 누를 때마다 준비 ↔ 준비 완료(본인 Player 값 NetKeys.Ready — 감싸는 층이라 Photon·Steam 같음)
public sealed class ReadyToggleAction : LobbyAction
{
    private readonly Func<string> readyLabel, doneLabel;
    private readonly Func<bool> blocked;

    public ReadyToggleAction(Func<string> readyLabel, Func<string> doneLabel, Func<bool> blocked)
    {
        this.readyLabel = readyLabel;
        this.doneLabel = doneLabel;
        this.blocked = blocked;
    }

    public static bool LocalReady => RoomState.IsReady(NetPlayer.Local);

    public override string Label => LocalReady ? doneLabel() : readyLabel();
    public override bool Interactable => !blocked();
    public override bool Highlighted => LocalReady;

    public override void Press()
    {
        if (blocked() || NetPlayer.Local == null) return;
        Net.State.SetPlayer(Net.Session.Local, new NetProps { { NetKeys.Ready, !LocalReady } });
    }
}
