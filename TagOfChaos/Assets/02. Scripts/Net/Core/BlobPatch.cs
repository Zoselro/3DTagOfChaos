using System;
using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 큰 바이트 값(EscapeState·거대 괴물·파괴·AI 경로)의 "바뀐 부분만"(§115 S2b, 습관 6).
    // 방장 복제 저장소는 방장이 인원수만큼 직접 보내므로, 몇 바이트만 바뀐 4~5 KB 상태를 통째로 보내지 않는다.
    // 두 가지 모양 중 작은 쪽을 고른다:
    //  - Runs: 길이가 같으면 다른 구간들만(가까운 구간은 합친다) — 아이템 위치·시각처럼 제자리 값이 바뀔 때
    //  - Trim: 길이가 다르면 앞뒤 같은 부분을 빼고 가운데만 — 목록에 하나가 들어가거나 빠질 때
    // 받는 쪽은 자기 사본(직전 값)에 덧대어 새 값을 만든다. 직전 값이 다르면(해시 불일치) 쓰지 않고 스냅숏을 다시 받는다.
    public static class BlobPatch
    {
        public const int MinBlobBytes = 128;     // 이보다 작으면 그냥 통째로
        public const float MaxRatio = 0.6f;      // 덧대기가 통째의 60%보다 크면 통째로
        public const int MergeGap = 8;           // 이만큼 이내로 떨어진 구간은 하나로 합친다(구간 머리 8바이트보다 싸다)
        private const byte ModeRuns = 0;
        private const byte ModeTrim = 1;

        public readonly struct Run
        {
            public readonly int Offset;
            public readonly int Length;

            public Run(int offset, int length)
            {
                Offset = offset;
                Length = length;
            }
        }

        // 덧대기를 쓸 만하면 writer에 쓰고 true. 아니면 아무것도 쓰지 않고 false(통째로 보내라).
        public static bool TryWrite(NetWriter w, byte[] previous, byte[] next)
        {
            if (previous == null || next == null || next.Length < MinBlobBytes) return false;
            int budget = (int)(next.Length * MaxRatio);

            int runsCost = int.MaxValue;
            List<Run> runs = null;
            if (previous.Length == next.Length)
            {
                runs = DiffRuns(previous, next);
                runsCost = 4;
                for (int i = 0; i < runs.Count; i++) runsCost += 8 + runs[i].Length;
            }
            Trim(previous, next, out int prefix, out int suffix);
            int trimCost = 12 + (next.Length - prefix - suffix);
            if (Math.Min(runsCost, trimCost) > budget) return false;

            w.WriteUInt(Hash(previous));
            w.WriteInt(previous.Length);
            if (runsCost <= trimCost)
            {
                w.WriteByte(ModeRuns);
                w.WriteInt(runs.Count);
                for (int i = 0; i < runs.Count; i++)
                {
                    w.WriteInt(runs[i].Offset);
                    w.WriteInt(runs[i].Length);
                    w.WriteBytes(next, runs[i].Offset, runs[i].Length);
                }
            }
            else
            {
                w.WriteByte(ModeTrim);
                w.WriteInt(next.Length);
                w.WriteInt(prefix);
                w.WriteInt(suffix);
                w.WriteBytes(next, prefix, next.Length - prefix - suffix);
            }
            return true;
        }

        // 직전 값에 덧대어 새 값을 만든다. 직전 값이 보낸 쪽과 다르면 null(스냅숏을 다시 받아야 한다).
        public static byte[] Read(NetReader r, byte[] previous)
        {
            uint hash = r.ReadUInt();
            int baseLength = r.ReadInt();
            byte mode = r.ReadByte();
            bool baseOk = previous != null && previous.Length == baseLength && Hash(previous) == hash;
            if (mode == ModeRuns)
            {
                int count = r.ReadInt();
                if (count < 0 || count > baseLength + 1) throw new NetReadException("BlobPatch: bad run count " + count);
                byte[] result = baseOk ? (byte[])previous.Clone() : null;
                for (int i = 0; i < count; i++)
                {
                    int offset = r.ReadInt();
                    int length = r.ReadInt();
                    if (offset < 0 || length < 0 || offset + length > baseLength || length > r.Remaining) throw new NetReadException("BlobPatch: bad run");
                    for (int k = 0; k < length; k++)
                    {
                        byte b = r.ReadByte();
                        if (result != null) result[offset + k] = b;
                    }
                }
                return result;
            }
            if (mode == ModeTrim)
            {
                int newLength = r.ReadInt();
                int prefix = r.ReadInt();
                int suffix = r.ReadInt();
                int middle = newLength - prefix - suffix;
                if (newLength < 0 || prefix < 0 || suffix < 0 || middle < 0 || prefix + suffix > baseLength || middle > r.Remaining)
                    throw new NetReadException("BlobPatch: bad trim");
                byte[] result = baseOk ? new byte[newLength] : null;
                if (result != null)
                {
                    Buffer.BlockCopy(previous, 0, result, 0, prefix);
                    Buffer.BlockCopy(previous, baseLength - suffix, result, newLength - suffix, suffix);
                }
                for (int k = 0; k < middle; k++)
                {
                    byte b = r.ReadByte();
                    if (result != null) result[prefix + k] = b;
                }
                return result;
            }
            throw new NetReadException("BlobPatch: unknown mode " + mode);
        }

        // 측정·시험용: 덧대기 크기(통째보다 크면 통째 크기)
        public static int CostOf(byte[] previous, byte[] next)
        {
            var w = new NetWriter(256);
            return TryWrite(w, previous, next) ? w.Length : (next != null ? next.Length : 0);
        }

        public static List<Run> DiffRuns(byte[] a, byte[] b)
        {
            var runs = new List<Run>();
            int n = Math.Min(a.Length, b.Length);
            int i = 0;
            while (i < n)
            {
                if (a[i] == b[i]) { i++; continue; }
                int start = i;
                int lastDiff = i;
                while (i < n && i - lastDiff <= MergeGap)
                {
                    if (a[i] != b[i]) lastDiff = i;
                    i++;
                }
                runs.Add(new Run(start, lastDiff - start + 1));
                i = lastDiff + 1;
            }
            return runs;
        }

        public static void Trim(byte[] a, byte[] b, out int prefix, out int suffix)
        {
            int n = Math.Min(a.Length, b.Length);
            prefix = 0;
            while (prefix < n && a[prefix] == b[prefix]) prefix++;
            suffix = 0;
            while (suffix < n - prefix && a[a.Length - 1 - suffix] == b[b.Length - 1 - suffix]) suffix++;
        }

        // FNV-1a 32비트(직전 값이 같은지 확인용 — 보안용 아님)
        public static uint Hash(byte[] data) => Hash(data, data.Length);

        // 앞 count 바이트만(NetWriter 버퍼처럼 뒤가 남는 배열 — §115 S4b 바뀐 것만 보내기)
        public static uint Hash(byte[] data, int count)
        {
            uint h = 2166136261u;
            for (int i = 0; i < count; i++) h = (h ^ data[i]) * 16777619u;
            return h;
        }
    }
}
