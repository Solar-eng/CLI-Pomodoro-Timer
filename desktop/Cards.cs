using System.Runtime.InteropServices;

namespace Odak;

/// <summary>Kart görünümlü, yuvarlak köşeli ve başlıklı panel.</summary>
class Card : Panel
{
    public string Title { get; set; } = "";
    public string Meta { get; set; } = "";
    public int Radius { get; set; } = 18;
    public Color TitleColor { get; set; } = Pal.Muted;

    public Card()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Pal.Panel)) Gfx.FillRound(g, r, Radius, b);
        using (var pen = new Pen(Pal.Line)) Gfx.DrawRound(g, r, Radius, pen);

        if (Title.Length > 0)
        {
            using var f = Fonts.Get(8.5f, FontStyle.Bold);
            TextRenderer.DrawText(g, Title.ToUpperInvariant(), f, new Point(16, 14), TitleColor, TextFormatFlags.NoPadding);
            if (Meta.Length > 0)
            {
                using var fm = Fonts.Get(8f);
                var sz = TextRenderer.MeasureText(Meta, fm, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, Meta, fm, new Point(Width - 16 - sz.Width, 15), Pal.Dim, TextFormatFlags.NoPadding);
            }
        }
    }
}

/// <summary>Halka ve kartın arkasındaki yumuşak ışık.</summary>
class GlowPanel : Panel
{
    public Color GlowColor { get; set; } = Pal.Accent;

    public GlowPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Pal.Panel)) g.FillRectangle(b, ClientRectangle);
        using (var b2 = new SolidBrush(Pal.Panel)) Gfx.FillRound(g, r, 24, b2);

        // üstten renkli ışık
        var glowRect = new Rectangle(r.X, r.Y, r.Width, Math.Min(r.Height, 260));
        using var path = Gfx.Round(r, 24);
        var old = g.Clip;
        g.SetClip(path);
        using (var lg = new System.Drawing.Drawing2D.LinearGradientBrush(
            glowRect, Color.FromArgb(56, GlowColor), Color.FromArgb(0, GlowColor), 90f))
            g.FillRectangle(lg, glowRect);
        g.Clip = old;

        using var pen = new Pen(Pal.Line);
        Gfx.DrawRound(g, r, 24, pen);
    }
}

/// <summary>Görev listesi satırı.</summary>
class TaskRow : Control
{
    public TaskItem Task { get; }
    public bool IsActive { get; set; }
    bool hover, boxHover;

    public event Action<TaskItem>? ToggleDone;
    public event Action<TaskItem>? SelectTask;
    public event Action<TaskItem>? DeleteTask;

    public TaskRow(TaskItem task)
    {
        Task = task;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
        Height = 38;
        Cursor = Cursors.Hand;
        Margin = new Padding(0, 0, 0, 5);
    }

    Rectangle BoxRect => new(8, (Height - 18) / 2, 18, 18);
    Rectangle DelRect => new(Width - 26, (Height - 22) / 2, 20, 22);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        bool b = BoxRect.Contains(e.Location), d = DelRect.Contains(e.Location);
        if (b != boxHover || d != hover) { boxHover = b; hover = d; Invalidate(); }
        Cursor = hover || boxHover ? Cursors.Hand : Cursors.Hand;
        base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hover = boxHover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        if (DelRect.Contains(e.Location)) DeleteTask?.Invoke(Task);
        else if (BoxRect.Contains(e.Location)) ToggleDone?.Invoke(Task);
        else SelectTask?.Invoke(Task);
        base.OnMouseClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Color fill = IsActive ? Color.FromArgb(30, Pal.Accent) : Gfx.Mix(Pal.Panel, Color.White, hover || boxHover ? 0.06f : 0.025f);
        using (var b = new SolidBrush(fill)) Gfx.FillRound(g, r, 10, b);
        if (IsActive)
        {
            using var pen = new Pen(Color.FromArgb(130, Pal.Accent));
            Gfx.DrawRound(g, r, 10, pen);
        }

        // onay kutusu
        var br = BoxRect;
        if (Task.Done)
        {
            using var b = new SolidBrush(Pal.Break);
            Gfx.FillRound(g, br, 5, b);
            using var pen = new Pen(Pal.Bg, 1.8f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
            g.DrawLines(pen, new[]
            {
                new PointF(br.X + 4, br.Y + 9),
                new PointF(br.X + 7.5f, br.Y + 12.5f),
                new PointF(br.X + 14, br.Y + 5.5f)
            });
        }
        else
        {
            using var pen = new Pen(Gfx.Mix(Pal.Line, Color.White, boxHover ? 0.5f : 0.22f), 1.4f);
            Gfx.DrawRound(g, br, 5, pen);
        }

        // etiket
        using var f = Fonts.Get(9.5f, Task.Done ? FontStyle.Regular : FontStyle.Regular);
        var textRect = new Rectangle(br.Right + 8, 0, Width - br.Right - 8 - 50, Height);
        TextRenderer.DrawText(g, Task.Label, f, textRect, Task.Done ? Pal.Dim : Pal.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        // pomodoro sayısı + sil
        int x = Width - 28;
        if (Task.Pomos > 0)
        {
            using var fp = Fonts.Get(8f, FontStyle.Bold);
            string n = Task.Pomos.ToString();
            var sz = TextRenderer.MeasureText(n, fp, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
            x -= sz.Width + 12;
            using (var b = new SolidBrush(Gfx.Mix(Pal.Accent, Pal.Panel, 0.55f)))
                g.FillEllipse(b, x - 2, Height / 2 - 9, 16, 18);
            TextRenderer.DrawText(g, n, fp, new Point(x + 4, Height / 2 - 7), Pal.Text, TextFormatFlags.NoPadding);
        }
        if (hover)
        {
            using var f2 = Fonts.Get(11f, FontStyle.Bold);
            TextRenderer.DrawText(g, "×", f2, new Rectangle(DelRect.X, 0, DelRect.Width, Height), Pal.Danger,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}

/// <summary>Geçmiş satırı.</summary>
class HistoryRow : Control
{
    readonly string left, right;
    public HistoryRow(string left, string right)
    {
        this.left = left; this.right = right;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
        Height = 28;
        Margin = new Padding(0, 0, 0, 4);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);
        using (var b = new SolidBrush(Gfx.Mix(Pal.Panel, Color.White, 0.03f)))
            Gfx.FillRound(g, new Rectangle(0, 0, Width, Height), 8, b);

        using var f = Fonts.Get(8.8f);
        TextRenderer.DrawText(g, left, f, new Rectangle(10, 0, Width - 70, Height), Pal.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, right, f, new Rectangle(Width - 62, 0, 52, Height), Pal.Text,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Üstteki küçük istatistik kutusu.</summary>
class StatBox : Control
{
    public string Value { get; set; } = "0";
    public string Caption { get; set; } = "";

    public StatBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
        Width = 96;
        Height = 52;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Gfx.Mix(Pal.Panel, Color.White, 0.035f))) Gfx.FillRound(g, r, 13, b);
        using (var pen = new Pen(Pal.Line)) Gfx.DrawRound(g, r, 13, pen);

        using var fv = Fonts.Get(12.5f, FontStyle.Bold);
        using var fc = Fonts.Get(7f, FontStyle.Bold);
        TextRenderer.DrawText(g, Value, fv, new Rectangle(0, 6, Width, 22), Pal.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, Caption.ToUpperInvariant(), fc, new Rectangle(0, 30, Width, 14), Pal.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
    }
}
