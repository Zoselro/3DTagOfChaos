using System;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 메시지 코드 → 처리기(§115.4.3). 지금의 OnEvent switch를 대체한다.
    // 코드가 1바이트라 배열로 바로 찾는다(사전 조회 없음). 처리기 목록은 바꿀 때마다 새 배열로 바꿔 끼워(복사 후 쓰기)
    // 분배 도중에 처리기가 자기 자신을 빼도 안전하다.
    public sealed class MessageRouter
    {
        private static readonly IMessageHandler[] Empty = new IMessageHandler[0];

        private readonly IMessageHandler[][] table = new IMessageHandler[256][];

        public void Add(byte code, IMessageHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            IMessageHandler[] current = table[code] ?? Empty;
            if (Array.IndexOf(current, handler) >= 0) return;
            var next = new IMessageHandler[current.Length + 1];
            Array.Copy(current, next, current.Length);
            next[current.Length] = handler;
            table[code] = next;
        }

        public void Remove(byte code, IMessageHandler handler)
        {
            IMessageHandler[] current = table[code];
            if (current == null) return;
            int index = Array.IndexOf(current, handler);
            if (index < 0) return;
            if (current.Length == 1)
            {
                table[code] = null;
                return;
            }
            var next = new IMessageHandler[current.Length - 1];
            if (index > 0) Array.Copy(current, 0, next, 0, index);
            if (index < current.Length - 1) Array.Copy(current, index + 1, next, index, current.Length - index - 1);
            table[code] = next;
        }

        public int CountFor(byte code) => table[code]?.Length ?? 0;

        // 처리기마다 본문 처음부터 읽게 한다. 깨진 메시지(NetReadException)는 그 처리기만 건너뛰고, 처리기 버그는 기록만 하고 다음으로 넘어간다.
        public int Dispatch(byte code, in MessageContext context, NetReader body)
        {
            IMessageHandler[] handlers = table[code];
            if (handlers == null) return 0;
            for (int i = 0; i < handlers.Length; i++)
            {
                body.Rewind();
                try
                {
                    handlers[i].Handle(context, body);
                }
                catch (NetReadException e)
                {
                    Debug.LogWarning("[Net] Dropped malformed message " + code + " from " + context.From + ": " + e.Message);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
            return handlers.Length;
        }
    }
}
