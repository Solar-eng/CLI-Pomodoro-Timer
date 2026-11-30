using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Odak;

/// <summary>Renk paleti (HTML sürümüyle aynı).</summary>
static class Pal
{
    public static readonly Color Bg = ColorTranslator.FromHtml("#0B0D12");
    public static readonly Color Panel = ColorTranslator.FromHtml("#12151D");
    public static readonly Color Panel2 = ColorTranslator.FromHtml("#171B25");
    public static readonly Color Panel3 = ColorTranslator.FromHtml("#1D2230");
    public static readonly Color Line = ColorTranslator.FromHtml("#242A38");
    public static readonly Color Text = ColorTranslator.FromHtml("#E9ECF3");
    public static readonly Color Muted = ColorTranslator.FromHtml("#8B93A7");
    public static readonly Color Dim = ColorTranslator.FromHtml("#5D657A");
    public static readonly Color Accent = ColorTranslator.FromHtml("#FF7A59");
    public static readonly Color Accent2 = ColorTranslator.FromHtml("#FFB27A");
    public static readonly Color Break = ColorTranslator.FromHtml("#4FD1C5");
    public static readonly Color Danger = ColorTranslator.FromHtml("#FF6B6B");
}

static class Fonts
{
    public static readonly string Family = PickFamily();
    static string PickFamily()
    {
        foreach (var f in new[] { "Segoe UI Variable Display", "Segoe UI", "Arial" })
            try { using var _ = new FontFamily(f); return f; } catch { }
        return "Arial";
    }
    public static Font Get(float size, FontStyle style = FontStyle.Regular) => new(Family, size, style, GraphicsUnit.Point);
}

/// <summary>Köşe yuvarlatma, renk geçişi ve yuvarlak buton gibi küçük yardımcılar.</summary>
static class Gfx
{
    public static GraphicsPath Round(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, Rectangle r, int radius, Brush b)
    {
        using var p = Round(r, radius);
        g.FillPath(b, p);
    }

    public static void DrawRound(Graphics g, Rectangle r, int radius, Pen pen)
    {
        using var p = Round(r, radius);
        g.DrawPath(pen, p);
    }

    public static void GradientRect(Graphics g, Rectangle r, Color a, Color b, int radius, float angle = 45f)
    {
        using var br = new LinearGradientBrush(r, a, b, angle);
        FillRound(g, r, radius, br);
    }

    public static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    public static void SetDoubleBuffered(Control c)
    {
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(c, true);
    }

    public static void EnableSmooth(Graphics g)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
    }
}

/// <summary>Sesli uyarı: küçük bir zil melodisi.</summary>
static class Chime
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    static extern bool PlaySound(string? snd, IntPtr h, uint flags);

    public static void Play(bool focusDone)
    {
        try
        {
            if (focusDone) Console.Beep(880, 140);
            else Console.Beep(660, 140);
        }
        catch { }
        try { PlaySound("SystemAsterisk", IntPtr.Zero, 0x00020000 /*SND_ALIAS*/ | 0x00000001 /*SND_ASYNC*/); } catch { }
    }
}
