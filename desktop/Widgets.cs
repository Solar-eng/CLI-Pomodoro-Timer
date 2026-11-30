using System.Drawing.Drawing2D;

namespace Odak;

/// <summary>Yuvarlak köşeli, kendi çizen buton.</summary>
class FlatButton : Button
{
    public int Radius { get; set; } = 12;
    public Color HoverColor { get; set; } = Pal.Panel3;
    public Color GradientFrom { get; set; } = Pal.Accent;
    public Color GradientTo { get; set; } = Pal.Accent2;
    public bool Gradient { get; set; }
    public Color BorderColor { get; set; } = Pal.Line;

    bool hover, down;

    public FlatButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Pal.Panel;
        ForeColor = Pal.Text;
        Font = Fonts.Get(10f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        if (down) r.Inflate(-1, -1);

        if (Gradient)
        {
            var a = hover ? Gfx.Mix(GradientFrom, Color.White, 0.12f) : GradientFrom;
            var b = hover ? Gfx.Mix(GradientTo, Color.White, 0.12f) : GradientTo;
            Gfx.GradientRect(g, r, a, b, Radius);
        }
        else
        {
            var fill = down ? Pal.Panel3 : hover ? HoverColor : BackColor;
            using (var br = new SolidBrush(fill)) Gfx.FillRound(g, r, Radius, br);
            if (Parent != null)
            {
                // yuvarlak köşelerin dışını üst panelin rengiyle kapat
                var parentColor = Parent is GlowPanel || Parent is Card ? Pal.Panel : Parent.BackColor;
                using var bg = new SolidBrush(parentColor);
                using var outer = Gfx.Round(r, Radius);
                var full = new Region(new Rectangle(0, 0, Width, Height));
                full.Exclude(outer);
                g.FillRegion(bg, full);
            }
            using var pen = new Pen(BorderColor);
            Gfx.DrawRound(g, r, Radius, pen);
        }

        TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Pomodoro halkası: arka plan, ilerleme yayı ve ortadaki süre.</summary>
class RingControl : Control
{
    public int RemainingSeconds { get; set; } = 25 * 60;
    public int TotalSeconds { get; set; } = 25 * 60;
    public Color RingColor { get; set; } = Pal.Accent;
    public string Phase { get; set; } = "ODAK ZAMANI";
    public int Dots { get; set; }
    public int DotsTotal { get; set; } = 4;

    public RingControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        BackColor = Pal.Panel;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using var b = new SolidBrush(Pal.Panel);
        e.Graphics.FillRectangle(b, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);

        int size = Math.Min(Width, Height) - 6;
        var box = new Rectangle((Width - size) / 2, (Height - size) / 2, size, size);
        int thick = Math.Max(8, (int)(size * 0.052f));
        var arcRect = new Rectangle(box.X + thick, box.Y + thick, size - thick * 2, size - thick * 2);

        using (var track = new Pen(Color.FromArgb(28, 255, 255, 255), thick)) g.DrawEllipse(track, arcRect);

        float pct = TotalSeconds > 0 ? 1f - (float)RemainingSeconds / TotalSeconds : 0f;
        pct = Math.Clamp(pct, 0f, 1f);
        if (pct > 0.0005f)
        {
            using var pen = new Pen(RingColor, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            // üstten saat yönünde
            g.DrawArc(pen, arcRect, -90f, 360f * pct);
        }

        // süre
        int mm = RemainingSeconds / 60, ss = RemainingSeconds % 60;
        string time = $"{mm:00}:{ss:00}";
        using var timeFont = Fonts.Get(size * 0.185f, FontStyle.Bold);
        var timeSize = g.MeasureString(time, timeFont);
        var centerY = box.Y + size / 2f;
        using (var b = new SolidBrush(Pal.Text))
            g.DrawString(time, timeFont, b, box.X + (size - timeSize.Width) / 2f, centerY - timeSize.Height * 0.62f);

        // aşama etiketi
        using var phaseFont = Fonts.Get(Math.Max(7.5f, size * 0.036f), FontStyle.Bold);
        var pSize = g.MeasureString(Phase, phaseFont);
        using (var b = new SolidBrush(Pal.Muted))
            g.DrawString(Phase, phaseFont, b, box.X + (size - pSize.Width) / 2f, centerY + timeSize.Height * 0.38f);

        // seans noktaları
        if (DotsTotal > 0)
        {
            float d = Math.Max(6f, size * 0.023f), gap = d * 1.9f;
            float totalW = DotsTotal * gap - (gap - d);
            float x0 = box.X + (size - totalW) / 2f;
            float y0 = centerY + timeSize.Height * 0.38f + pSize.Height + d * 0.9f;
            for (int i = 0; i < DotsTotal; i++)
            {
                var rect = new RectangleF(x0 + i * gap, y0, d, d);
                using var b = new SolidBrush(i < Dots ? RingColor : Color.FromArgb(45, 255, 255, 255));
                g.FillEllipse(b, rect);
            }
        }
    }
}

/// <summary>Kenarlıksız, yuvarlak metin kutusu.</summary>
class PillTextBox : Panel
{
    public readonly TextBox Box = new();
    public Color BorderColor { get; set; } = Pal.Line;

    public PillTextBox(string placeholder)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
        Height = 38;
        Padding = new Padding(12, 9, 12, 9);

        Box.BorderStyle = BorderStyle.None;
        Box.BackColor = Pal.Panel3;
        Box.ForeColor = Pal.Text;
        Box.Font = Fonts.Get(9.5f);
        Box.PlaceholderText = placeholder;
        Box.Dock = DockStyle.Fill;
        Box.Margin = Padding.Empty;
        Controls.Add(Box);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Gfx.EnableSmooth(e.Graphics);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Pal.Panel3)) Gfx.FillRound(e.Graphics, r, 12, b);
        using var pen = new Pen(BorderColor);
        Gfx.DrawRound(e.Graphics, r, 12, pen);
    }
}

/// <summary>Küçük, yuvarlak ve renkli sayı alanı (ayarlar için).</summary>
class SpinBox : Panel
{
    public readonly NumericUpDown Box = new();
    public string Caption { get; set; } = "";

    public SpinBox(string caption, int min, int max, int value, int width = 96)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
        Caption = caption;
        Height = 34;
        Width = width;

        Box.BorderStyle = BorderStyle.None;
        Box.BackColor = Pal.Panel3;
        Box.ForeColor = Pal.Text;
        Box.Font = Fonts.Get(9.5f, FontStyle.Bold);
        Box.Minimum = min;
        Box.Maximum = max;
        Box.Value = Math.Clamp(value, min, max);
        Box.TextAlign = HorizontalAlignment.Center;
        Box.Controls[0].Visible = false; // ok düğmelerini gizle
        Box.Width = 42;
        Box.SetBounds(2, 7, 42, 22);
        try
        {
            var btn = Box.Controls[0];
            btn.Visible = false;
            btn.Width = 0;
            btn.Left = Box.Width;
        }
        catch { }
        Box.Margin = Padding.Empty;
        Controls.Add(Box);

        var cap = new Label
        {
            Text = caption,
            AutoSize = false,
            ForeColor = Pal.Muted,
            Font = Fonts.Get(9f),
            BackColor = Pal.Panel3,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        cap.SetBounds(46, 7, width - 50, 22);
        Controls.Add(cap);

        Box.ValueChanged += (_, _) => OnValueChanged?.Invoke();
    }

    public event Action? OnValueChanged;
    public int Value { get => (int)Box.Value; set => Box.Value = Math.Clamp(value, (int)Box.Minimum, (int)Box.Maximum); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Gfx.EnableSmooth(e.Graphics);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(Pal.Panel3)) Gfx.FillRound(e.Graphics, r, 10, b);
        using var pen = new Pen(Pal.Line);
        Gfx.DrawRound(e.Graphics, r, 10, pen);
    }
}

/// <summary>Renkli küçük anahtar (toggle).</summary>
class ToggleSwitch : Control
{
    public bool Checked { get; set; }
    public string Caption { get; set; } = "";
    bool hover;

    public ToggleSwitch(string caption, bool value)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Pal.Panel;
        Caption = caption;
        Checked = value;
        Height = 26;
        Cursor = Cursors.Hand;
    }

    public event Action<bool>? OnToggle;

    protected override void OnClick(EventArgs e)
    {
        Checked = !Checked;
        Invalidate();
        OnToggle?.Invoke(Checked);
        base.OnClick(e);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Gfx.EnableSmooth(g);
        int w = 38, h = 21, y = (Height - h) / 2;
        var track = new Rectangle(0, y, w, h);
        using (var b = new SolidBrush(Checked ? Pal.Accent : Gfx.Mix(Pal.Line, Color.White, hover ? 0.10f : 0.04f)))
            Gfx.FillRound(g, track, h / 2, b);

        int kd = h - 4;
        var knob = new Rectangle(Checked ? w - kd - 2 : 2, y + 2, kd, kd);
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, knob);

        using var f = Fonts.Get(9f);
        TextRenderer.DrawText(g, Caption, f, new Rectangle(w + 10, 0, Width - w - 10, Height),
            hover ? Pal.Text : Pal.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
