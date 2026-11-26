using System;
using System.Collections.Generic;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 음성 채팅(§115 S6 IVoiceService, 결정 2): 개발 빌드 = Photon Voice(PhotonVoiceService), 출시 빌드 = Steam 음성(SteamVoiceService).
    // 화면 쪽(누르면서 말하기·녹음기 중 음소거·말하는 사람을 캐릭터 머리에 두기)은 게임의 VoiceChat이 이 인터페이스만 보고 한다.
    public interface IVoiceService : IDisposable
    {
        bool IsCapturing { get; }          // 마이크를 쓰는 중(설정 창 소리 막대)
        float InputLevel { get; }          // 0~1
        bool MicrophoneOn { get; set; }    // 녹음기 아이템이 녹음하는 동안 마이크를 넘긴다
        bool Transmit { get; set; }        // 지금 보내는가(누르면서 말하기/항상 말하기)
        void SetDevice(string device);     // 마이크 장치(지원하지 않는 방식은 무시)
        IReadOnlyList<VoiceSpeaker> Speakers { get; } // 말하는 사람별 소리(번호를 모르면 Slot = -1)
        void Tick();
    }

    // 원격 한 사람의 소리. 게임이 Source를 캐릭터 머리로 옮기고 음량을 정한다.
    public sealed class VoiceSpeaker
    {
        public int Slot { get; internal set; } = -1;
        public AudioSource Source { get; }

        public VoiceSpeaker(AudioSource source) { Source = source; }
        public VoiceSpeaker(int slot, AudioSource source) { Slot = slot; Source = source; }
        public void SetSlot(int slot) => Slot = slot; // Photon Voice는 음성 방 번호 → 게임 번호 짝을 나중에 찾는다
    }

    // 만들 때 게임이 주는 것: 붙일 오브젝트, 말하는 사람 소리 틀(3D AudioSource 설정·음량 처리 컴포넌트)
    public sealed class VoiceSetup
    {
        public GameObject Root;
        public GameObject SpeakerTemplate;
    }

    // 방식 이름 → 음성 서비스 만들기. 방식(Photon·Steam)이 스스로 등록한다 — 게임은 Net.Mode만 넘긴다.
    public static class NetVoiceRegistry
    {
        private static readonly Dictionary<string, Func<VoiceSetup, IVoiceService>> factories =
            new Dictionary<string, Func<VoiceSetup, IVoiceService>>(StringComparer.Ordinal);

        public static void Register(string mode, Func<VoiceSetup, IVoiceService> factory)
        {
            if (!string.IsNullOrEmpty(mode) && factory != null) factories[mode] = factory;
        }

        public static bool Has(string mode) => mode != null && factories.ContainsKey(mode);

        // 그 방식의 음성이 없으면(Local 등) null — 음성 없이 돈다
        public static IVoiceService Create(string mode, VoiceSetup setup)
        {
            if (mode == null || !factories.TryGetValue(mode, out Func<VoiceSetup, IVoiceService> factory)) return null;
            try { return factory(setup); }
            catch (Exception e)
            {
                Debug.LogWarning($"[Voice] Voice for '{mode}' could not start: {e.Message}");
                return null;
            }
        }
    }
}
