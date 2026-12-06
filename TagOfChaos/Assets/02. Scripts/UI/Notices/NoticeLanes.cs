using System.Collections.Generic;
using UnityEngine;

// 알림판 줄 종류(Request1009Plan.md §101.3).
public enum NoticeLaneKind { Toast, Warning, Timer }

public readonly struct HudNotice
{
    public const float DefaultHold = 2.5f;
    public readonly string Text;
    public readonly bool Alert;
    public readonly float Hold;
    public HudNotice(string text, bool alert = false, float hold = DefaultHold) { Text = text; Alert = alert; Hold = hold; }
}

// 글 알림을 받는 곳(추상화). 게임 맵에서는 HudNoticeBoard, 그 밖(대기실)에서는 없다.
public interface INoticeSink
{
    void Post(NoticeLaneKind lane, HudNotice notice);
    void Clear(NoticeLaneKind lane, bool instant = false);
}

// 줄 하나의 공통 틀(상속). 보이기 방식은 종류마다 다르다(다형성).
public abstract class NoticeLane
{
    protected readonly RectTransform Root;
    protected NoticeLane(RectTransform root) => Root = root;
    public RectTransform Area => Root;
    public abstract void Show(HudNotice n);
    public abstract void Hide(bool instant);
    public abstract void Tick(float dt);
}

// 쌓이는 알림: 최대 Rows줄, 새 알림이 맨 위, 앞의 것은 아래로. 줄은 처음에 만든 것을 돌려 쓴다(풀).
public sealed class StackLane : NoticeLane
{
    public const int Rows = 3;
    public const float RowHeight = 48f, RowStep = 56f;   // A안: 줄 사이 8(간격 단계 4·8·16)
    public const float FontSize = 26f;      // A안: 글자 단계 22(재료 글)·26(알림)·28(경고)·44(타이머)
    public const float MergeSeconds = 1f;   // 같은 글이 이 안에 또 오면 합친다

    private readonly NoticeRow[] pool = new NoticeRow[Rows];
    private readonly List<NoticeRow> shown = new List<NoticeRow>(Rows);   // 0 = 맨 위(가장 새것)

    public StackLane(RectTransform root, float width) : base(root)
    {
        for (int i = 0; i < Rows; i++)
        {
            pool[i] = NoticeRow.Create(root, "Row" + i, width, RowHeight, FontSize, HudWood.TextColor);
            pool[i].SlideTo(0f, instant: true);
        }
    }

    public int VisibleCount => shown.Count;
    public int PoolSize => pool.Length;
    public NoticeRow PoolRow(int i) => pool[i];
    public string TextAt(int i) => i < shown.Count ? shown[i].Shown : null;

    public override void Show(HudNotice n)
    {
        NoticeRow same = shown.Find(r => r.Message == n.Text && r.Age < MergeSeconds);
        if (same != null) { same.Bump(); return; }
        NoticeRow row = shown.Count < Rows ? Free() : shown[shown.Count - 1];   // 꽉 차면 가장 오래된 줄을 다시 쓴다
        shown.Remove(row);
        shown.Insert(0, row);
        row.Set(n.Text, n.Alert, n.Hold);
        row.SlideTo(0f, instant: true);
        Layout();
    }

    public override void Hide(bool instant)
    {
        foreach (NoticeRow r in shown) r.Hide();
        shown.Clear();
    }

    public override void Tick(float dt)
    {
        bool changed = false;
        for (int i = shown.Count - 1; i >= 0; i--)
            if (!shown[i].Tick(dt)) { shown.RemoveAt(i); changed = true; }
        foreach (NoticeRow r in pool) if (!shown.Contains(r)) r.Tick(dt);
        if (changed) Layout();
    }

    private void Layout()
    {
        for (int i = 0; i < shown.Count; i++) shown[i].SlideTo(-i * RowStep);
    }

    private NoticeRow Free()
    {
        foreach (NoticeRow r in pool) if (!shown.Contains(r)) return r;
        return pool[0];
    }
}

// 켜 두는 경고(낙하 경고): 켜면 FadeIn초에 걸쳐 나타나고 끌 때까지 남는다.
public sealed class StickyLane : NoticeLane
{
    public const float FadeSeconds = 0.3f;
    public const float FontSize = 28f;      // A안: 나무 알림판 + 연한 주황 글(알림 26보다 한 단계 크게)
    public const float RowHeight = 52f;
    private readonly NoticeRow row;
    private bool want;
    private float alpha;

    public StickyLane(RectTransform root, float width, Color textColor) : base(root)
    {
        row = NoticeRow.Create(root, "Warning", width, RowHeight, FontSize, textColor);
        row.SlideTo(0f, instant: true);
    }

    public bool IsOn => want;
    public string Text => row.Shown;
    public NoticeRow Row => row;

    public override void Show(HudNotice n)
    {
        // 보이는 중이거나 사라지는 중인 같은 글은 다시 Set하지 않는다(크기 연출이 다시 튀지 않게, 줄 알파만 다시 올라간다).
        if (!row.Visible || row.Message != n.Text) row.Set(n.Text, false, -1f);   // keeps its own warm text (the alert tint and badge are for toasts)
        want = true;
    }

    public override void Hide(bool instant)
    {
        want = false;
        if (instant) { alpha = 0f; row.Hide(); }
    }

    public override void Tick(float dt)
    {
        alpha = Mathf.MoveTowards(alpha, want ? 1f : 0f, dt / FadeSeconds);
        float appear = row.TickAppear(dt);
        row.SetAlpha(appear * alpha);   // 등장 연출(페이드+크기)과 줄 페이드를 함께 쓴다
        if (!want && alpha <= 0f && row.Visible) row.Hide();
    }
}

// 값만 바뀌는 글(마녀 타이머): 깜빡임 없이 글만 바꾼다.
public sealed class ValueLane : NoticeLane
{
    private readonly NoticeRow row;
    private bool on;

    public ValueLane(RectTransform root, float width, float fontSize, Color textColor) : base(root)
    {
        row = NoticeRow.Create(root, "Value", width, 60f, fontSize, textColor, withBackground: false);
        row.SlideTo(0f, instant: true);
    }

    public bool IsOn => on;
    public string Text => row.Shown;

    public override void Show(HudNotice n)
    {
        if (!on) { row.Set(n.Text, false, -1f); on = true; }
        else row.SetText(n.Text);
    }

    public override void Hide(bool instant) { on = false; row.Hide(); }
    public override void Tick(float dt) { }
}
