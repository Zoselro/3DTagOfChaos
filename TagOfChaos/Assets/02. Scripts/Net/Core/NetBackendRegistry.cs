using System;
using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 빌드에 들어간 네트워크 방식 목록. 각 백엔드 어셈블리가 스스로 등록한다(Photon: NET_PHOTON, Steam: NET_STEAM).
    // 그래서 팩토리는 #if 없이 이름으로만 고르고, 출시 빌드에서 Photon 어셈블리가 빠지면 목록에서도 저절로 빠진다.
    public static class NetBackendRegistry
    {
        private static readonly Dictionary<string, Func<INetBackend>> creators =
            new Dictionary<string, Func<INetBackend>>(StringComparer.OrdinalIgnoreCase);

        static NetBackendRegistry()
        {
            creators[NetModes.Local] = () => new LocalBackend();
        }

        public static void Register(string mode, Func<INetBackend> creator)
        {
            if (string.IsNullOrEmpty(mode)) throw new ArgumentException("Mode name is empty", nameof(mode));
            creators[mode] = creator ?? throw new ArgumentNullException(nameof(creator));
        }

        public static bool IsAvailable(string mode) => !string.IsNullOrEmpty(mode) && creators.ContainsKey(mode);

        public static IEnumerable<string> Modes => creators.Keys;

        public static bool TryCreate(string mode, out INetBackend backend)
        {
            backend = null;
            if (string.IsNullOrEmpty(mode) || !creators.TryGetValue(mode, out Func<INetBackend> create)) return false;
            backend = create();
            return backend != null;
        }
    }
}
