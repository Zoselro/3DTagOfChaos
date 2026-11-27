using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TagOfChaos.Networking
{
    // 정수 자리 번호표(§115 S3 net.slots, Request1127 R7). 64비트 ID는 상태(int 칸)에 넣지 않으므로 방장이 1, 2, 3…을 나눠 로비 데이터에 적는다.
    // 글 형식: "#=4;76561…=1;76561…=3;" — "#"은 다음에 줄 번호. 방장이 바뀌어도 이미 쓴 번호를 다시 주지 않는다.
    //  - 손님: 방장이 쓴 글로 통째로 바꾼다(Load) — 지운 줄도 그대로 반영된다(예전 ReadSlots는 더하기만 했다).
    //  - 방장: 지금 멤버에게 번호를 준다(Assign). 나간 사람은 '나갔다' 알림을 보낸 뒤에 지운다(Forget·Prune).
    public sealed class SlotTable
    {
        private const string NextKey = "#";

        private readonly Dictionary<ulong, int> slotOf = new Dictionary<ulong, int>();
        private readonly Dictionary<int, ulong> idOf = new Dictionary<int, ulong>();
        private readonly List<ulong> scratch = new List<ulong>();
        private int next = 1;

        public string Text { get; private set; }
        public int Count => slotOf.Count;
        public int Next => next;

        public int SlotOf(ulong id) => slotOf.TryGetValue(id, out int slot) ? slot : 0;
        public ulong IdOf(int slot) => idOf.TryGetValue(slot, out ulong id) ? id : 0UL;
        public bool Contains(ulong id) => slotOf.ContainsKey(id);

        // 손님: 방장이 쓴 글로 통째로 바꾼다. 같은 글이거나 빈 글이면 아무것도 하지 않는다. 바뀌었으면 true.
        public bool Load(string text)
        {
            if (string.IsNullOrEmpty(text) || text == Text) return false;
            slotOf.Clear();
            idOf.Clear();
            next = 1;
            foreach (string pair in text.Split(';'))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0 || !int.TryParse(pair.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) || value <= 0) continue;
                string key = pair.Substring(0, eq);
                if (key == NextKey)
                {
                    next = Math.Max(next, value);
                    continue;
                }
                if (!ulong.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong id) || id == 0) continue;
                if (idOf.ContainsKey(value)) continue; // 같은 번호가 두 번이면 앞의 것만(망가진 글 방어)
                slotOf[id] = value;
                idOf[value] = id;
                next = Math.Max(next, value + 1);
            }
            Text = text;
            return true;
        }

        // 방장: 번호가 없는 멤버에게 다음 번호를 준다. 바뀌었으면 true(→ 로비 데이터에 Text를 쓴다).
        public bool Assign(in LobbyView view)
        {
            bool changed = false;
            for (int i = 0; i < view.Members.Count; i++)
            {
                ulong id = view.Members[i];
                if (id == 0 || slotOf.ContainsKey(id)) continue;
                slotOf[id] = next;
                idOf[next] = id;
                next++;
                changed = true;
            }
            if (changed) Text = Format();
            return changed;
        }

        // 방장: 나간 사람 한 명을 지운다(나갔다 알림을 보낸 뒤). 바뀌었으면 true.
        public bool Forget(ulong id)
        {
            if (!slotOf.TryGetValue(id, out int slot)) return false;
            slotOf.Remove(id);
            idOf.Remove(slot);
            Text = Format();
            return true;
        }

        // 방장: 멤버가 아니고 keep도 아닌 줄을 모두 지운다(방장을 넘겨받았을 때 — 그 사이 나간 사람). 바뀌었으면 true.
        public bool Prune(in LobbyView view, ICollection<ulong> keep)
        {
            scratch.Clear();
            foreach (ulong id in slotOf.Keys)
                if (!view.Has(id) && (keep == null || !keep.Contains(id))) scratch.Add(id);
            for (int i = 0; i < scratch.Count; i++)
            {
                idOf.Remove(slotOf[scratch[i]]);
                slotOf.Remove(scratch[i]);
            }
            if (scratch.Count == 0) return false;
            Text = Format();
            return true;
        }

        public void Clear()
        {
            slotOf.Clear();
            idOf.Clear();
            next = 1;
            Text = null;
        }

        private string Format()
        {
            var sb = new StringBuilder(24 * (slotOf.Count + 1));
            sb.Append(NextKey).Append('=').Append(next.ToString(CultureInfo.InvariantCulture)).Append(';');
            foreach (KeyValuePair<ulong, int> kv in slotOf)
                sb.Append(kv.Key.ToString(CultureInfo.InvariantCulture)).Append('=').Append(kv.Value.ToString(CultureInfo.InvariantCulture)).Append(';');
            return sb.ToString();
        }
    }
}
