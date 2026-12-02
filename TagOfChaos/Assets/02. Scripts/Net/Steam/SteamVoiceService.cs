using System.Collections.Generic;
using Steamworks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TagOfChaos.Networking
{
    // 출시 빌드 음성(§115 S6, 결정 2 — 무료, Valve 중계). SteamUser 음성 녹음이 압축(Opus)까지 해 주므로 그 조각을 감싸는 층 음성 통로
    // (NetChannel.Voice, 믿을 수 없는 전송)로 남에게 보낸다. 받는 쪽은 풀어서(DecompressVoice) 말하는 사람마다 하나인 AudioSource에 흘린다.
    internal sealed class SteamVoiceService : IVoiceService, IMessageHandler
    {
        private const int MaxPacket = 8 * 1024;
        private const float SpeakerBufferSeconds = 1f;

        private readonly VoiceSetup setup;
        private readonly INetMessenger messenger;
        private readonly byte[] captured = new byte[MaxPacket];
        private readonly byte[] incoming = new byte[MaxPacket];
        private readonly byte[] decoded = new byte[48000 * 2];       // 16비트 모노 1초
        private readonly NetWriter writer = new NetWriter(MaxPacket + 8);
        private readonly List<VoiceSpeaker> speakers = new List<VoiceSpeaker>();
        private readonly Dictionary<int, StreamingVoice> streams = new Dictionary<int, StreamingVoice>();
        private readonly uint sampleRate;
        private bool microphoneOn = true;
        private float level;

        public SteamVoiceService(VoiceSetup setup)
        {
            this.setup = setup;
            sampleRate = SteamUser.GetVoiceOptimalSampleRate();
            if (sampleRate == 0) sampleRate = 24000;
            messenger = Net.Messages;
            messenger.Register(NetInternalCodes.Voice, this);
            SteamUser.StartVoiceRecording();
        }

        public bool IsCapturing => microphoneOn;
        public float InputLevel => level;
        public bool Transmit { get; set; }
        public IReadOnlyList<VoiceSpeaker> Speakers => speakers;

        public bool MicrophoneOn
        {
            get => microphoneOn;
            set
            {
                if (microphoneOn == value) return;
                microphoneOn = value;
                if (value) SteamUser.StartVoiceRecording();
                else SteamUser.StopVoiceRecording();
            }
        }

        public void SetDevice(string device) { } // Steam은 시스템 기본 마이크를 쓴다

        public void Tick()
        {
            level = Mathf.MoveTowards(level, 0f, Time.unscaledDeltaTime * 2f);
            if (!microphoneOn) return;
            if (SteamUser.GetAvailableVoice(out uint available) != EVoiceResult.k_EVoiceResultOK || available == 0) return;
            if (SteamUser.GetVoice(true, captured, (uint)captured.Length, out uint written) != EVoiceResult.k_EVoiceResultOK || written == 0) return;
            level = 1f; // Steam은 소리 크기를 주지 않는다 — 말소리가 잡힌 동안 막대를 채운다
            if (!Transmit || !Net.Session.InRoom) return;
            writer.Reset();
            writer.WriteBytes(captured, 0, (int)written);
            SendToListeners();
        }

        // Request1202 #6: 들을 수 있는 사람에게만 보낸다(형식은 그대로, 대상만 좁힌다). 모두 들으면 지금처럼 한 번에.
        private void SendToListeners()
        {
            INetSession session = Net.Session;
            int me = session.LocalSlot();
            IReadOnlyList<PlayerId> players = session.Players;
            int heard = 0, others = 0;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i] == session.Local) continue;
                others++;
                if (VoiceAudience.CanHear(me, session.ToSlot(players[i]))) heard++;
            }
            if (heard == 0) return;
            if (heard == others) { messenger.Send(NetTarget.Others, NetInternalCodes.Voice, writer, NetChannel.Voice); return; }
            for (int i = 0; i < players.Count; i++)
                if (players[i] != session.Local && VoiceAudience.CanHear(me, session.ToSlot(players[i])))
                    messenger.Send(NetTarget.Only(players[i]), NetInternalCodes.Voice, writer, NetChannel.Voice);
        }

        public void Handle(in MessageContext context, NetReader body)
        {
            if (context.IsLocal || body.Remaining <= 0) return;
            int slot = Net.Session.ToSlot(context.From);
            if (slot <= 0) return;
            if (!VoiceAudience.CanHear(slot, Net.Session.LocalSlot())) return; // Request1202 #6: 받는 쪽도 한 번 더 거른다
            int length = Mathf.Min(body.Remaining, incoming.Length);
            for (int i = 0; i < length; i++) incoming[i] = body.ReadByte(); // 받을 때마다 새 배열을 만들지 않는다
            if (SteamUser.DecompressVoice(incoming, (uint)length, decoded, (uint)decoded.Length, out uint bytes, sampleRate) != EVoiceResult.k_EVoiceResultOK) return;
            StreamOf(slot).Push(decoded, (int)bytes);
        }

        private StreamingVoice StreamOf(int slot)
        {
            if (streams.TryGetValue(slot, out StreamingVoice stream) && stream.Source != null) return stream;
            GameObject go = setup.SpeakerTemplate != null ? Object.Instantiate(setup.SpeakerTemplate, setup.Root.transform) : new GameObject("Speaker");
            go.name = "Speaker " + slot;
            go.SetActive(true);
            AudioSource source = go.GetComponent<AudioSource>() ?? go.AddComponent<AudioSource>();
            stream = new StreamingVoice(source, (int)sampleRate, SpeakerBufferSeconds);
            streams[slot] = stream;
            speakers.Add(new VoiceSpeaker(slot, source));
            return stream;
        }

        public void Dispose()
        {
            messenger.Unregister(NetInternalCodes.Voice, this);
            if (microphoneOn) SteamUser.StopVoiceRecording();
            foreach (StreamingVoice s in streams.Values) if (s.Source != null) Object.Destroy(s.Source.gameObject);
            streams.Clear();
            speakers.Clear();
        }

        // 받은 PCM을 고리 버퍼에 쌓고 오디오 스레드(OnAudioRead)가 꺼내 간다. 모자라면 무음.
        private sealed class StreamingVoice
        {
            public readonly AudioSource Source;
            private readonly float[] ring;
            private readonly object gate = new object();
            private int read, write, count;

            public StreamingVoice(AudioSource source, int rate, float seconds)
            {
                Source = source;
                ring = new float[Mathf.Max(1024, (int)(rate * seconds))];
                source.clip = AudioClip.Create("SteamVoice", rate, 1, rate, true, OnAudioRead);
                source.loop = true;
                source.Play();
            }

            public void Push(byte[] pcm16, int bytes)
            {
                lock (gate)
                    for (int i = 0; i + 1 < bytes; i += 2)
                    {
                        if (count == ring.Length) { read = (read + 1) % ring.Length; count--; } // 넘치면 오래된 것부터 버린다(지연이 쌓이지 않게)
                        ring[write] = (short)(pcm16[i] | (pcm16[i + 1] << 8)) / 32768f;
                        write = (write + 1) % ring.Length;
                        count++;
                    }
            }

            private void OnAudioRead(float[] data)
            {
                lock (gate)
                    for (int i = 0; i < data.Length; i++)
                    {
                        if (count == 0) { data[i] = 0f; continue; }
                        data[i] = ring[read];
                        read = (read + 1) % ring.Length;
                        count--;
                    }
            }
        }
    }

    internal static class SteamVoiceRegistration
    {
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => NetVoiceRegistry.Register(NetModes.Steam, setup => new SteamVoiceService(setup));
    }
}
