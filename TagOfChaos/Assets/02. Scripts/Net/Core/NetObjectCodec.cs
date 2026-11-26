using System;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 예전 RaiseEvent 내용(object / object[])을 바이트로 옮기는 변환기(§115 S1, 어댑터).
    // Photon이 실어 보내던 기본 타입만 다룬다 — 받는 쪽은 예전과 같은 타입(int는 int, byte는 byte)을 그대로 받으므로
    // 내용을 해석하던 게임 코드(ToolHitReceiver·ProjectileSystem.OnSpawn 등)를 바꾸지 않고 Photon·Steam 어디로든 보낼 수 있다.
    // 새 메시지는 타입이 있는 INetMessage 구조체를 쓴다(§115.4.4). 이 변환기는 옮겨 오는 동안의 다리다.
    public static class NetObjectCodec
    {
        public const int MaxDepth = 4;

        private enum Tag : byte
        {
            Null = 0,
            Bool = 1,
            Byte = 2,
            Short = 3,
            Int = 4,
            Long = 5,
            Float = 6,
            Double = 7,
            String = 8,
            Vector3 = 9,
            Quaternion = 10,
            Vector2 = 11,
            ByteArray = 20,
            IntArray = 21,
            FloatArray = 22,
            StringArray = 23,
            ObjectArray = 24,
            Props = 25,
        }

        public static void Write(NetWriter w, object value) => Write(w, value, 0);

        private static void Write(NetWriter w, object value, int depth)
        {
            if (depth > MaxDepth) throw new ArgumentException("NetObjectCodec: nesting too deep");
            switch (value)
            {
                case null: w.WriteByte((byte)Tag.Null); return;
                case bool v: w.WriteByte((byte)Tag.Bool); w.WriteBool(v); return;
                case byte v: w.WriteByte((byte)Tag.Byte); w.WriteByte(v); return;
                case short v: w.WriteByte((byte)Tag.Short); w.WriteShort(v); return;
                case int v: w.WriteByte((byte)Tag.Int); w.WriteInt(v); return;
                case long v: w.WriteByte((byte)Tag.Long); w.WriteLong(v); return;
                case float v: w.WriteByte((byte)Tag.Float); w.WriteFloat(v); return;
                case double v: w.WriteByte((byte)Tag.Double); w.WriteDouble(v); return;
                case string v: w.WriteByte((byte)Tag.String); w.WriteString(v); return;
                case Vector3 v: w.WriteByte((byte)Tag.Vector3); w.WriteVector3(v); return;
                case Quaternion v: w.WriteByte((byte)Tag.Quaternion); w.WriteQuaternion(v); return;
                case Vector2 v: w.WriteByte((byte)Tag.Vector2); w.WriteFloat(v.x); w.WriteFloat(v.y); return;
                case byte[] v: w.WriteByte((byte)Tag.ByteArray); w.WriteBlob(v); return;
                case int[] v: w.WriteByte((byte)Tag.IntArray); w.WriteIntArray(v); return;
                case float[] v:
                    w.WriteByte((byte)Tag.FloatArray);
                    w.WriteInt(v.Length);
                    for (int i = 0; i < v.Length; i++) w.WriteFloat(v[i]);
                    return;
                case string[] v:
                    w.WriteByte((byte)Tag.StringArray);
                    w.WriteInt(v.Length);
                    for (int i = 0; i < v.Length; i++) w.WriteString(v[i]);
                    return;
                case NetProps v:
                    w.WriteByte((byte)Tag.Props);
                    w.WriteInt(v.Count);
                    foreach (System.Collections.Generic.KeyValuePair<string, object> kv in v)
                    {
                        w.WriteString(kv.Key);
                        Write(w, kv.Value, depth + 1);
                    }
                    return;
                case object[] v:
                    w.WriteByte((byte)Tag.ObjectArray);
                    w.WriteInt(v.Length);
                    for (int i = 0; i < v.Length; i++) Write(w, v[i], depth + 1);
                    return;
                default:
                    throw new ArgumentException("NetObjectCodec: unsupported type " + value.GetType().FullName);
            }
        }

        public static object Read(NetReader r) => Read(r, 0);

        private static object Read(NetReader r, int depth)
        {
            if (depth > MaxDepth) throw new NetReadException("NetObjectCodec: nesting too deep");
            var tag = (Tag)r.ReadByte();
            switch (tag)
            {
                case Tag.Null: return null;
                case Tag.Bool: return r.ReadBool();
                case Tag.Byte: return r.ReadByte();
                case Tag.Short: return r.ReadShort();
                case Tag.Int: return r.ReadInt();
                case Tag.Long: return r.ReadLong();
                case Tag.Float: return r.ReadFloat();
                case Tag.Double: return r.ReadDouble();
                case Tag.String: return r.ReadString();
                case Tag.Vector3: return r.ReadVector3();
                case Tag.Quaternion: return r.ReadQuaternion();
                case Tag.Vector2: return new Vector2(r.ReadFloat(), r.ReadFloat());
                case Tag.ByteArray: return r.ReadBlob();
                case Tag.IntArray: return r.ReadIntArray();
                case Tag.FloatArray:
                {
                    int n = ReadLength(r, 4);
                    var a = new float[n];
                    for (int i = 0; i < n; i++) a[i] = r.ReadFloat();
                    return a;
                }
                case Tag.StringArray:
                {
                    int n = ReadLength(r, 2);
                    var a = new string[n];
                    for (int i = 0; i < n; i++) a[i] = r.ReadString();
                    return a;
                }
                case Tag.ObjectArray:
                {
                    int n = ReadLength(r, 1);
                    var a = new object[n];
                    for (int i = 0; i < n; i++) a[i] = Read(r, depth + 1);
                    return a;
                }
                case Tag.Props:
                {
                    int n = ReadLength(r, 3);
                    var props = new NetProps();
                    for (int i = 0; i < n; i++)
                    {
                        string key = r.ReadString();
                        props[key] = Read(r, depth + 1);
                    }
                    return props;
                }
                default:
                    throw new NetReadException("NetObjectCodec: unknown tag " + (byte)tag);
            }
        }

        // 길이 칸을 믿기 전에 남은 바이트로 상한을 건다(조작된 길이로 큰 배열을 만들지 않게)
        private static int ReadLength(NetReader r, int minBytesPerItem)
        {
            int n = r.ReadInt();
            if (n < 0 || n > NetReader.MaxArrayLength || (long)n * minBytesPerItem > r.Remaining)
                throw new NetReadException("NetObjectCodec: bad length " + n);
            return n;
        }
    }
}
