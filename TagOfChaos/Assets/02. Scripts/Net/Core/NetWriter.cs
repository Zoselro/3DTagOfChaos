using System;
using System.Text;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 할당 없이 다시 쓰는 바이트 쓰기(§115.4.4). 리틀 엔디언 고정 — 두 백엔드가 같은 바이트를 실어 나른다.
    public sealed class NetWriter
    {
        public const int MaxStringBytes = ushort.MaxValue;

        private byte[] buffer;
        private int length;

        public NetWriter(int capacity = 256)
        {
            buffer = new byte[Math.Max(16, capacity)];
        }

        public byte[] Buffer => buffer;
        public int Length => length;

        public void Reset() => length = 0;

        public byte[] ToArray()
        {
            var copy = new byte[length];
            System.Buffer.BlockCopy(buffer, 0, copy, 0, length);
            return copy;
        }

        public void WriteByte(byte v)
        {
            Ensure(1);
            buffer[length++] = v;
        }

        public void WriteBool(bool v) => WriteByte(v ? (byte)1 : (byte)0);

        public void WriteShort(short v)
        {
            Ensure(2);
            buffer[length++] = (byte)v;
            buffer[length++] = (byte)(v >> 8);
        }

        public void WriteUShort(ushort v) => WriteShort(unchecked((short)v));

        public void WriteInt(int v)
        {
            Ensure(4);
            buffer[length++] = (byte)v;
            buffer[length++] = (byte)(v >> 8);
            buffer[length++] = (byte)(v >> 16);
            buffer[length++] = (byte)(v >> 24);
        }

        public void WriteUInt(uint v) => WriteInt(unchecked((int)v));

        public void WriteULong(ulong v)
        {
            WriteInt(unchecked((int)v));
            WriteInt(unchecked((int)(v >> 32)));
        }

        public void WriteLong(long v) => WriteULong(unchecked((ulong)v));

        public void WriteFloat(float v) => WriteInt(BitConverter.SingleToInt32Bits(v));

        public void WriteDouble(double v) => WriteLong(BitConverter.DoubleToInt64Bits(v));

        public void WriteVector3(Vector3 v)
        {
            WriteFloat(v.x);
            WriteFloat(v.y);
            WriteFloat(v.z);
        }

        public void WriteQuaternion(Quaternion q)
        {
            WriteFloat(q.x);
            WriteFloat(q.y);
            WriteFloat(q.z);
            WriteFloat(q.w);
        }

        // 길이(ushort) + UTF-8. null은 빈 문자열로 보낸다.
        public void WriteString(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                WriteUShort(0);
                return;
            }
            int count = Encoding.UTF8.GetByteCount(s);
            if (count > MaxStringBytes) throw new ArgumentException("String too long for NetWriter: " + count + " bytes");
            WriteUShort((ushort)count);
            Ensure(count);
            length += Encoding.UTF8.GetBytes(s, 0, s.Length, buffer, length);
        }

        // 길이(int) + 내용. null은 길이 0.
        public void WriteBlob(byte[] data)
        {
            int count = data == null ? 0 : data.Length;
            WriteInt(count);
            if (count > 0) WriteBytes(data, 0, count);
        }

        // 길이 없이 그대로 붙인다(패킷 머리 + 본문을 이을 때)
        public void WriteBytes(byte[] src, int offset, int count)
        {
            if (count <= 0) return;
            Ensure(count);
            System.Buffer.BlockCopy(src, offset, buffer, length, count);
            length += count;
        }

        public void WriteIntArray(int[] values)
        {
            int count = values == null ? 0 : values.Length;
            WriteInt(count);
            for (int i = 0; i < count; i++) WriteInt(values[i]);
        }

        private void Ensure(int extra)
        {
            int need = length + extra;
            if (need <= buffer.Length) return;
            int size = buffer.Length * 2;
            while (size < need) size *= 2;
            Array.Resize(ref buffer, size);
        }
    }
}
