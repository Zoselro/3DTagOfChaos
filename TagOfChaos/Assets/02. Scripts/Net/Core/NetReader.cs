using System;
using System.Text;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 받은 바이트를 읽는다(§115.4.4). 모자라면 NetReadException — 받는 쪽(MessageRouter)이 잡아서 그 메시지만 버린다.
    public sealed class NetReader
    {
        public const int MaxArrayLength = 1 << 16;

        private readonly byte[] buffer;
        private readonly int start;
        private readonly int end;
        private int position;

        public NetReader(byte[] buffer) : this(buffer, 0, buffer == null ? 0 : buffer.Length) { }

        public NetReader(byte[] buffer, int offset, int count)
        {
            this.buffer = buffer ?? Array.Empty<byte>();
            if (offset < 0 || count < 0 || offset + count > this.buffer.Length) throw new ArgumentOutOfRangeException(nameof(count));
            start = offset;
            end = offset + count;
            position = offset;
        }

        public int Remaining => end - position;
        public int Position => position - start;

        // 같은 메시지를 여러 처리기가 읽을 때 처음으로 되돌린다
        public void Rewind() => position = start;

        // 모르는 칸(예: 아직 생성되지 않은 개체의 위치)을 건너뛴다(§115 S4b)
        public void Skip(int count)
        {
            if (count < 0) throw new NetReadException("Skip: negative count " + count);
            Need(count);
            position += count;
        }

        public byte ReadByte()
        {
            Need(1);
            return buffer[position++];
        }

        public bool ReadBool() => ReadByte() != 0;

        public short ReadShort()
        {
            Need(2);
            short v = (short)(buffer[position] | (buffer[position + 1] << 8));
            position += 2;
            return v;
        }

        public ushort ReadUShort() => unchecked((ushort)ReadShort());

        public int ReadInt()
        {
            Need(4);
            int v = buffer[position] | (buffer[position + 1] << 8) | (buffer[position + 2] << 16) | (buffer[position + 3] << 24);
            position += 4;
            return v;
        }

        public uint ReadUInt() => unchecked((uint)ReadInt());

        public ulong ReadULong()
        {
            ulong lo = unchecked((uint)ReadInt());
            ulong hi = unchecked((uint)ReadInt());
            return lo | (hi << 32);
        }

        public long ReadLong() => unchecked((long)ReadULong());

        public float ReadFloat() => BitConverter.Int32BitsToSingle(ReadInt());

        public double ReadDouble() => BitConverter.Int64BitsToDouble(ReadLong());

        public Vector3 ReadVector3() => new Vector3(ReadFloat(), ReadFloat(), ReadFloat());

        public Quaternion ReadQuaternion() => new Quaternion(ReadFloat(), ReadFloat(), ReadFloat(), ReadFloat());

        public string ReadString()
        {
            int count = ReadUShort();
            if (count == 0) return string.Empty;
            Need(count);
            string s = Encoding.UTF8.GetString(buffer, position, count);
            position += count;
            return s;
        }

        public byte[] ReadBlob()
        {
            int count = ReadInt();
            if (count < 0) throw new NetReadException("Negative blob length " + count);
            Need(count);
            var data = new byte[count];
            System.Buffer.BlockCopy(buffer, position, data, 0, count);
            position += count;
            return data;
        }

        public int[] ReadIntArray()
        {
            int count = ReadInt();
            if (count < 0 || count > MaxArrayLength) throw new NetReadException("Bad array length " + count);
            Need(count * 4);
            var values = new int[count];
            for (int i = 0; i < count; i++) values[i] = ReadInt();
            return values;
        }

        private void Need(int count)
        {
            if (count < 0 || end - position < count)
                throw new NetReadException("Read past end: need " + count + ", have " + (end - position));
        }
    }

    public sealed class NetReadException : Exception
    {
        public NetReadException(string message) : base(message) { }
    }
}
