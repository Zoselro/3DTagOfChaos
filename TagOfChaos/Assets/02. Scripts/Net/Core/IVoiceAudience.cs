namespace TagOfChaos.Networking
{
    // Request1202 #6: 누가 누구의 목소리를 듣는가(계약). 감싸는 층(음성 서비스)은 게임 상태를 모르고 이것만 묻는다.
    // 유령(ghost) = 판 중 사망·탈출한 사람. 유령의 말은 유령에게만 가고, 산 사람의 말은 모두가 듣는다(유령은 관전하며 듣는다).
    public interface IVoiceAudience
    {
        bool IsGhost(int slot);
        bool CanHear(int speaker, int listener);
    }

    public static class VoiceAudienceRules
    {
        public static bool CanHear(bool speakerGhost, bool listenerGhost) => !speakerGhost || listenerGhost;
    }

    // 유령 판정만 하위 클래스가 정하고, 듣는 규칙은 하나로 둔다(템플릿 메서드)
    public abstract class VoiceAudienceBase : IVoiceAudience
    {
        public abstract bool IsGhost(int slot);

        public bool CanHear(int speaker, int listener) =>
            speaker == listener || VoiceAudienceRules.CanHear(IsGhost(speaker), IsGhost(listener));
    }

    // 기본: 모두 산 사람 = 모두가 모두를 듣는다(지금 동작)
    public sealed class EveryoneHearsAudience : VoiceAudienceBase
    {
        public override bool IsGhost(int slot) => false;
    }

    // 등록 창구. 게임이 판 규칙을 등록하고, 없으면 기본(모두 듣기).
    public static class VoiceAudience
    {
        private static readonly IVoiceAudience everyone = new EveryoneHearsAudience();
        private static IVoiceAudience current;

        public static IVoiceAudience Current => current ?? everyone;
        public static bool IsDefault => current == null;

        public static void Register(IVoiceAudience audience) => current = audience;
        public static void Unregister(IVoiceAudience audience) { if (ReferenceEquals(current, audience)) current = null; }

        public static bool IsGhost(int slot) => slot > 0 && Current.IsGhost(slot);
        public static bool CanHear(int speaker, int listener) => Current.CanHear(speaker, listener);
    }
}
