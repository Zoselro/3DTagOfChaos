using NUnit.Framework;
using TagOfChaos.Networking;

// Request1207 눈 표정 공유 값(NetKeys.EyeExpression, NetEyeExpression): 쓰기 정책·묶기/풀기·시각 넘침.
public class NetEyeExpressionTests
{
    private static readonly PlayerId Host = new PlayerId(1UL);
    private static readonly PlayerId Owner = new PlayerId(2UL);
    private static readonly PlayerId Other = new PlayerId(3UL);

    [Test]
    public void Key_IsPlayerRoundSelf()
    {
        bool found = false;
        foreach (NetKeys.Scope s in NetKeys.Scopes)
        {
            if (s.Key != NetKeys.EyeExpression) continue;
            found = true;
            Assert.AreEqual(NetKeys.Target.Player, s.Target);
            Assert.AreEqual(NetKeys.Lifetime.Round, s.Lifetime, "cleared when the round ends or the player leaves");
            Assert.AreEqual(NetKeys.Writer.Self, s.Writer);
        }
        Assert.IsTrue(found, "EyeExpression must be declared in NetKeys.Scopes");
        Assert.IsTrue(NetKeys.IsSelfKey(NetKeys.EyeExpression));
        Assert.IsFalse(NetKeys.IsMasterKey(NetKeys.EyeExpression, NetKeys.Target.Player));
        CollectionAssert.Contains(NetKeys.RoundSelfPlayerKeys, NetKeys.EyeExpression);
    }

    [Test]
    public void WritePolicy_OnlyOwnerWrites()
    {
        var policy = new NetKeysWritePolicy();
        Assert.IsTrue(policy.CanWritePlayer(Owner, Host, Owner, NetKeys.EyeExpression), "owner writes own expression");
        Assert.IsTrue(policy.CanWritePlayer(Host, Host, Host, NetKeys.EyeExpression), "host writes own expression");
        Assert.IsFalse(policy.CanWritePlayer(Other, Host, Owner, NetKeys.EyeExpression), "another client cannot write it");
        Assert.IsFalse(policy.CanWritePlayer(Host, Host, Owner, NetKeys.EyeExpression), "host cannot write someone else's expression");
        Assert.IsFalse(policy.CanWritePlayer(PlayerId.None, Host, Owner, NetKeys.EyeExpression));
        Assert.IsFalse(policy.CanWriteRoom(Owner, Host, NetKeys.EyeExpression), "not a room key for non-hosts");
    }

    [Test]
    public void PackUnpack_RoundTrips()
    {
        int[] stamps = { 0, 1, -1, 123456789, int.MaxValue, int.MinValue };
        for (int e = 0; e < NetEyeExpression.Count; e++)
        {
            foreach (int at in stamps)
            {
                object raw = NetEyeExpression.Pack(e, at);
                Assert.IsTrue(NetEyeExpression.TryUnpack(raw, out int expression, out int back), e + "/" + at);
                Assert.AreEqual(e, expression);
                Assert.AreEqual(at, back);
            }
        }
    }

    [Test]
    public void Unpack_RejectsBadValues()
    {
        Assert.IsFalse(NetEyeExpression.TryUnpack(null, out int e, out int at));
        Assert.AreEqual(NetEyeExpression.Default, e);
        Assert.AreEqual(0, at);
        Assert.IsFalse(NetEyeExpression.TryUnpack(2, out e, out at), "int is not the packed form");
        Assert.IsFalse(NetEyeExpression.TryUnpack(NetEyeExpression.Pack(NetEyeExpression.Count, 10), out e, out at), "expression out of range");
        Assert.IsFalse(NetEyeExpression.TryUnpack(NetEyeExpression.Pack(-1, 10), out e, out at), "negative expression");
        Assert.AreEqual(NetEyeExpression.Default, e);
    }

    [Test]
    public void Age_HandlesStampWrap()
    {
        Assert.AreEqual(1.5f, NetEyeExpression.AgeSeconds(2500, 1000), 1e-4f);
        int at = int.MaxValue - 999;
        int now = unchecked(at + 2000);
        Assert.Less(now, 0, "now wrapped past int.MaxValue");
        Assert.AreEqual(2f, NetEyeExpression.AgeSeconds(now, at), 1e-4f);
        Assert.AreEqual(-2f, NetEyeExpression.AgeSeconds(at, now), 1e-4f, "future stamp across the wrap is negative");

        object raw = NetEyeExpression.Pack(3, at);
        Assert.IsTrue(NetEyeExpression.TryUnpack(raw, out int e, out int back));
        Assert.AreEqual(3, e);
        Assert.AreEqual(2f, NetEyeExpression.AgeSeconds(now, back), 1e-4f, "packed stamp keeps wrap arithmetic");
    }

    [Test]
    public void Changed_DetectsKey()
    {
        Assert.IsTrue(NetEyeExpression.Changed(new NetProps { { NetKeys.EyeExpression, 0L } }));
        Assert.IsFalse(NetEyeExpression.Changed(new NetProps { { NetKeys.Ready, true } }));
        Assert.IsFalse(NetEyeExpression.Changed(null));
    }
}
