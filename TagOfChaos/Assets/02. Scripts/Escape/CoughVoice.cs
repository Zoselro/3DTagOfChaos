// using Photon.Pun; // §115 S7
using UnityEngine;

// §109 C1 수색 폭탄 기침 소리를 그 사람의 캐릭터 목소리로. SearchBombFx는 "누구의 기침"만 묻는다.
public interface ICoughVoice
{
    SoundId For(Transform body);
}

public sealed class CharacterCoughVoice : ICoughVoice
{
    // SkinCatalog 순서: 0 기본 쿠키, 1 마카롱 할아버지, 2 몽블랑 백작, 3 에이드 공주, 4 붕어빵 소년
    private static readonly SoundId[] ByCharacter =
        { SoundId.CoughCookie, SoundId.CoughMacaron, SoundId.CoughMontBlanc, SoundId.CoughAde, SoundId.CoughBungeo };

    // 캐릭터 번호 → 소리(순수 계산 — 시험). 모르는 번호면 옛 기침.
    public static SoundId ForCharacter(int character) =>
        character >= 0 && character < ByCharacter.Length ? ByCharacter[character] : SoundId.Cough;

    public SoundId For(Transform body)
    {
        NetEntity view = body != null ? body.GetComponentInParent<NetEntity>() : null;
        if (view == null || view.Owner == null) return SoundId.Cough;
        return ForCharacter(PlayerSkinApplier.CharacterIndexOf(view.Owner));
    }
}
