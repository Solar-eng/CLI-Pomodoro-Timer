using System.Runtime.InteropServices;

namespace Odak;

public partial class MainForm : Form
{
    // ---------- Windows ----------
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 0x2, WM_NCHITTEST = 0x84;
    const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
    const int ResizeBorder = 6;

    // ---------- durum ----------
    AppState s;
    string mode = "focus";
    int remaining;
    bool running;
    DateTime endAt;
    System.Windows.Forms.Timer tick = new() { Interval = 250 };
    System.Windows.Forms.Timer clock = new() { Interval = 1000 };
    System.Windows.Forms.Timer toastTimer = new() { Interval = 3200 };

    // ---------- kontroller ----------
    readonly List<FlatButton> modeButtons = new();
    RingControl ring = null!;
    Size taskCardBox, historyCardBox;
    GlowPanel hero = null!;
    Panel heroOuter = null!;
    FlatButton startBtn = null!, resetBtn = null!, skipBtn = null!;
    Label taskLine = null!;
    FlowLayoutPanel taskFlow = null!, historyFlow = null!;
    PillTextBox taskInput = null!;
    Label taskMeta = null!, historyMeta = null!;
    StatBox statToday = null!, statTotal = null!, statMin = null!;
    ToggleSwitch autoNext = null!, sound = null!, topMost = null!;
    SpinBox spFocus = null!, spShort = null!, spLong = null!, spEvery = null!;
    Panel titleBar = null!;
    Control toast = null!;
    bool dragging;

    public MainForm()
    {
        s = AppState.Load();
        BuildUi();
        WireEvents();

        remaining = ModeSeconds(mode);
        tick.Tick += (_, _) => OnTick();
        clock.Tick += (_, _) => { if (!toast.Visible) clock.Stop(); };
        toastTimer.Tick += (_, _) => { toast.Visible = false; toastTimer.Stop(); };

        RefreshAll();
        if (s.WindowX > -100 && s.WindowY > -100 && s.WindowX < 4000 && s.WindowY < 4000)
            StartPosition = FormStartPosition.Manual;
        TopMost = s.Settings.TopMost;
        topMost.Checked = s.Settings.TopMost;
        topMost.Invalidate();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (s.WindowX > -100 && s.WindowY > -100)
            Location = new Point(s.WindowX, s.WindowY);
        else
        {
            var wa = Screen.PrimaryScreen!.WorkingArea;
            Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
        }
    }

    // =====================================================================
    //  ARAYÜZ
    // =====================================================================
    void BuildUi()
    {
        SuspendLayout();

        Text = "Odak · 25/5";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1060, 700);
        MinimumSize = new Size(940, 620);
        BackColor = Pal.Bg;
        DoubleBuffered = true;
        Font = Fonts.Get(9.5f);
        KeyPreview = true;
        Padding = new Padding(1);

        // --- başlık çubuğu ---
        titleBar = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Pal.Bg };
        titleBar.Resize += (_, _) => titleBar.Invalidate();
        titleBar.Paint += TitleBar_Paint;
        titleBar.MouseDown += TitleBar_MouseDown;
        titleBar.MouseMove += (_, e) => { if (dragging) { var p = PointToScreen(e.Location); Location = new Point(p.X - dragOffset.X, p.Y - dragOffset.Y); } };
        titleBar.MouseUp += (_, _) => dragging = false;
        titleBar.MouseDoubleClick += (_, _) => WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        Controls.Add(titleBar);

        var logo = new Panel { Size = new Size(38, 38), Location = new Point(22, 14), BackColor = Pal.Bg };
        logo.Paint += (_, e) =>
        {
            Gfx.EnableSmooth(e.Graphics);
            Gfx.GradientRect(e.Graphics, new Rectangle(0, 0, 37, 37), Pal.Accent, Pal.Accent2, 12);
            using var f = Fonts.Get(13f, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, "◎", f, new Rectangle(0, 0, 37, 38), Color.FromArgb(27, 15, 11),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        titleBar.Controls.Add(logo);

        var t1 = new Label
        {
            Text = "Odak", AutoSize = true, Location = new Point(70, 14), ForeColor = Pal.Text,
            Font = Fonts.Get(11.5f, FontStyle.Bold), BackColor = Pal.Bg
        };
        var t2 = new Label
        {
            Text = "25 dk çalış · 5 dk dinlen", AutoSize = true, Location = new Point(71, 36), ForeColor = Pal.Muted,
            Font = Fonts.Get(8.5f), BackColor = Pal.Bg
        };
        titleBar.Controls.Add(t1);
        titleBar.Controls.Add(t2);

        // istatistikler (sağa hizalı: Yerleşimde ayarlanır)
        statToday = new StatBox { Caption = "Bugün" };
        statTotal = new StatBox { Caption = "Toplam" };
        statMin = new StatBox { Caption = "Dakika" };
        titleBar.Controls.Add(statToday);
        titleBar.Controls.Add(statTotal);
        titleBar.Controls.Add(statMin);

        var minBtn = WinButton("–", Pal.Muted);
        var closeBtn = WinButton("✕", Pal.Muted);
        minBtn.Click += (_, _) => WindowState = FormWindowState.Minimized;
        closeBtn.Click += (_, _) => Close();
        titleBar.Controls.Add(minBtn);
        titleBar.Controls.Add(closeBtn);
        titleBar.Resize += (_, _) =>
        {
            int right = titleBar.Width - 18;
            closeBtn.Location = new Point(right - 32, 16);
            minBtn.Location = new Point(right - 32 - 36, 16);
            int statsRight = right - 32 - 36 - 22;
            statMin.Location = new Point(statsRight - 96, 14);
            statTotal.Location = new Point(statsRight - 96 * 2 - 8, 14);
            statToday.Location = new Point(statsRight - 96 * 3 - 16, 14);
        };

        // --- ana yerleşim ---
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Pal.Bg,
            Padding = new Padding(20, 0, 20, 20),
            ColumnCount = 2,
            RowCount = 1
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 342));
        Controls.Add(body);
        body.BringToFront();

        // === SOL: zamanlayıcı ===
        heroOuter = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 16, 0), BackColor = Pal.Bg };
        body.Controls.Add(heroOuter, 0, 0);
        hero = new GlowPanel { BackColor = Pal.Panel };
        heroOuter.Controls.Add(hero);

        var modeBar = new Panel { Height = 42, Width = 320, BackColor = Pal.Panel, Name = "modeBar" };
        modeBar.Paint += (_, e) =>
        {
            Gfx.EnableSmooth(e.Graphics);
            var r = new Rectangle(0, 0, modeBar.Width - 1, modeBar.Height - 1);
            using (var b = new SolidBrush(Gfx.Mix(Pal.Panel, Color.White, 0.045f))) Gfx.FillRound(e.Graphics, r, 20, b);
            using var pen = new Pen(Pal.Line);
            Gfx.DrawRound(e.Graphics, r, 20, pen);
        };
        hero.Controls.Add(modeBar);
        string[] labels = { "Odak", "Kısa mola", "Uzun mola" };
        string[] keys = { "focus", "short", "long" };
        int bx = 5;
        for (int i = 0; i < 3; i++)
        {
            var b = new FlatButton
            {
                Text = labels[i],
                Tag = keys[i],
                Size = new Size(i == 0 ? 78 : 96, 32),
                Location = new Point(bx, 5),
                Radius = 16,
                Font = Fonts.Get(9f, FontStyle.Bold),
                ForeColor = Pal.Muted,
                BackColor = Pal.Panel
            };
            b.Click += (_, _) => SwitchMode((string)b.Tag!, false);
            modeButtons.Add(b);
            modeBar.Controls.Add(b);
            bx += b.Width + 2;
        }
        modeBar.Width = bx + 4;

        ring = new RingControl { Size = new Size(320, 320), BackColor = Pal.Panel };
        hero.Controls.Add(ring);

        startBtn = new FlatButton
        {
            Text = "Başlat",
            Size = new Size(190, 52),
            Radius = 16,
            Gradient = true,
            ForeColor = Color.FromArgb(27, 15, 11),
            Font = Fonts.Get(12f, FontStyle.Bold)
        };
        startBtn.Click += (_, _) => Toggle();
        hero.Controls.Add(startBtn);

        resetBtn = IconButton("⟲", "Sıfırla");
        resetBtn.Click += (_, _) => ResetTimer();
        hero.Controls.Add(resetBtn);

        skipBtn = IconButton("⏭", "Atla");
        skipBtn.Click += (_, _) => Skip();
        hero.Controls.Add(skipBtn);

        taskLine = new Label
        {
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Pal.Muted,
            Font = Fonts.Get(9.5f),
            BackColor = Pal.Panel,
            Height = 26
        };
        hero.Controls.Add(taskLine);

        heroOuter.Resize += (_, _) => LayoutHero();
        LayoutHero();

        // === SAĞ: kartlar ===
        var side = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Pal.Bg,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0)
        };
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 37));
        side.RowStyles.Add(new RowStyle(SizeType.Percent, 23));
        body.Controls.Add(side, 1, 0);

        // --- görevler ---
        var taskWrap = new Panel { Dock = DockStyle.Fill, BackColor = Pal.Bg, Margin = new Padding(0, 0, 0, 12) };
        var taskCard = new Card { Title = "Görevler" };
        taskWrap.Controls.Add(taskCard);
        taskWrap.Resize += (_, _) => FitCard(taskWrap, taskCard);
        taskMeta = new Label { BackColor = Pal.Panel, AutoSize = false, ForeColor = Pal.Dim, Font = Fonts.Get(8f), TextAlign = ContentAlignment.MiddleRight };
        taskCard.Controls.Add(taskMeta);

        taskInput = new PillTextBox("Ne üzerinde çalışacaksın?");
        taskCard.Controls.Add(taskInput);

        var addBtn = new FlatButton
        {
            Text = "+",
            Size = new Size(38, 38),
            Radius = 12,
            Font = Fonts.Get(14f, FontStyle.Regular),
            BackColor = Gfx.Mix(Pal.Panel, Color.White, 0.07f),
            HoverColor = Gfx.Mix(Pal.Panel, Color.White, 0.14f)
        };
        addBtn.Click += (_, _) => AddTask();
        taskCard.Controls.Add(addBtn);
        taskInput.Box.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { AddTask(); e.SuppressKeyPress = true; } };

        taskFlow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Pal.Panel,
            Padding = new Padding(0)
        };
        taskCard.Controls.Add(taskFlow);

        taskCard.Resize += (_, _) =>
        {
            int pad = 14;
            taskMeta.SetBounds(taskCard.Width - 16 - 70, 12, 70, 16);
            taskInput.SetBounds(pad, 36, taskCard.Width - pad * 2 - 46, 38);
            addBtn.Location = new Point(taskCard.Width - pad - 38, 36);
            taskFlow.SetBounds(pad, 84, taskCard.Width - pad * 2, taskCard.Height - 84 - 12);
            taskCardBox = taskFlow.Size;
            TrimTaskRows();
        };
        taskFlow.Resize += (_, _) => ResizeRows();
        side.Controls.Add(taskWrap, 0, 0);

        // --- ayarlar ---
        var setWrap = new Panel { Dock = DockStyle.Fill, BackColor = Pal.Bg, Margin = new Padding(0, 0, 0, 12) };
        var setCard = new Card { Title = "Ayarlar" };
        setWrap.Controls.Add(setCard);
        setWrap.Resize += (_, _) => FitCard(setWrap, setCard);
        spFocus = new SpinBox("dk", 1, 180, s.Settings.Focus);
        spShort = new SpinBox("dk", 1, 120, s.Settings.Short);
        spLong = new SpinBox("dk", 1, 180, s.Settings.Long);
        spEvery = new SpinBox("seans", 2, 12, s.Settings.LongEvery);
        foreach (var sp in new[] { spFocus, spShort, spLong, spEvery }) setCard.Controls.Add(sp);

        spFocus.OnValueChanged += () => { s.Settings.Focus = spFocus.Value; SettingChanged(); };
        spShort.OnValueChanged += () => { s.Settings.Short = spShort.Value; SettingChanged(); };
        spLong.OnValueChanged += () => { s.Settings.Long = spLong.Value; SettingChanged(); };
        spEvery.OnValueChanged += () => { s.Settings.LongEvery = spEvery.Value; s.Cycle = Math.Min(s.Cycle, s.Settings.LongEvery - 1); SettingChanged(); };

        autoNext = new ToggleSwitch("Otomatik geçiş", s.Settings.AutoNext);
        autoNext.OnToggle += v => { s.Settings.AutoNext = v; Save(); };
        sound = new ToggleSwitch("Sesli uyarı", s.Settings.Sound);
        sound.OnToggle += v => { s.Settings.Sound = v; Save(); };
        topMost = new ToggleSwitch("Üstte kal", s.Settings.TopMost);
        topMost.OnToggle += v => { s.Settings.TopMost = v; TopMost = v; Save(); };
        setCard.Controls.Add(autoNext);
        setCard.Controls.Add(sound);
        setCard.Controls.Add(topMost);

        setCard.Resize += (_, _) =>
        {
            int pad = 14, w = setCard.Width - pad * 2;
            int colW = (w - 8) / 2;
            spFocus.SetBounds(pad, 38, colW, 34);
            spShort.SetBounds(pad + colW + 8, 38, colW, 34);
            spLong.SetBounds(pad, 78, colW, 34);
            spEvery.SetBounds(pad + colW + 8, 78, colW, 34);
            autoNext.SetBounds(pad, 120, w, 26);
            sound.SetBounds(pad, 148, w, 26);
            topMost.SetBounds(pad, 176, w, 26);
        };
        side.Controls.Add(setWrap, 0, 1);

        // --- geçmiş ---
        var hisWrap = new Panel { Dock = DockStyle.Fill, BackColor = Pal.Bg, Margin = new Padding(0) };
        var hisCard = new Card { Title = "Bugünün geçmişi" };
        hisWrap.Controls.Add(hisCard);
        hisWrap.Resize += (_, _) => FitCard(hisWrap, hisCard);
        historyMeta = new Label { BackColor = Pal.Panel, AutoSize = false, ForeColor = Pal.Dim, Font = Fonts.Get(8f), TextAlign = ContentAlignment.MiddleRight };
        hisCard.Controls.Add(historyMeta);
        historyFlow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = false,
            BackColor = Pal.Panel
        };
        hisCard.Controls.Add(historyFlow);
        hisCard.Resize += (_, _) =>
        {
            historyMeta.SetBounds(hisCard.Width - 16 - 70, 12, 70, 16);
            historyFlow.SetBounds(14, 38, hisCard.Width - 28, hisCard.Height - 50);
            historyCardBox = historyFlow.Size;
            TrimHistoryRows();
        };
        historyFlow.Resize += (_, _) => ResizeRows();
        historyFlow.ControlAdded += (_, _) => TrimHistoryRows();
        side.Controls.Add(hisWrap, 0, 2);

        // --- bildirim ---
        toast = new Control
        {
            Visible = false,
            Size = new Size(400, 46),
            BackColor = Pal.Bg
        };
        toast.Paint += (_, e) =>
        {
            Gfx.EnableSmooth(e.Graphics);
            var r = new Rectangle(0, 0, toast.Width - 1, toast.Height - 1);
            using (var b = new SolidBrush(Color.FromArgb(24, 28, 38))) Gfx.FillRound(e.Graphics, r, 14, b);
            using var pen = new Pen(Pal.Line);
            Gfx.DrawRound(e.Graphics, r, 14, pen);
            using var f = Fonts.Get(9.5f);
            TextRenderer.DrawText(e.Graphics, toast.Text, f, r, Pal.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        Controls.Add(toast);
        toast.BringToFront();
        toast.Resize += (_, _) => toast.Left = (ClientSize.Width - toast.Width) / 2;

        ResumeLayout();
    }

    FlatButton WinButton(string text, Color color) => new()
    {
        Text = text,
        Size = new Size(32, 30),
        Radius = 9,
        Font = Fonts.Get(10f, FontStyle.Bold),
        ForeColor = color,
        BackColor = Pal.Bg,
        HoverColor = Pal.Panel3
    };

    FlatButton IconButton(string glyph, string tip) => new()
    {
        Text = glyph,
        Size = new Size(46, 46),
        Radius = 14,
        Font = Fonts.Get(13f, FontStyle.Regular),
        ForeColor = Pal.Text,
        BackColor = Gfx.Mix(Pal.Panel, Color.White, 0.06f),
        HoverColor = Gfx.Mix(Pal.Panel, Color.White, 0.12f)
    };

    static void FitCard(Control wrap, Control card)
    {
        int m = 6;
        card.SetBounds(m, m, Math.Max(10, wrap.Width - m * 2), Math.Max(10, wrap.Height - m * 2));
    }

    void LayoutHero()
    {
        if (heroOuter.Width < 10) return;
        int m = 6;
        hero.SetBounds(m, m, Math.Max(10, heroOuter.Width - m * 2), Math.Max(10, heroOuter.Height - m * 2));
        int w = hero.Width, h = hero.Height;
        int ringSize = Math.Min((int)(h * 0.46f), w - 200);
        ringSize = Math.Clamp(ringSize, 190, 340);
        ring.Size = new Size(ringSize, ringSize);

        var modeBar = hero.Controls.Find("modeBar", false).FirstOrDefault();
        if (modeBar != null) modeBar.Location = new Point((w - modeBar.Width) / 2, 30);

        int top = modeBar != null ? modeBar.Bottom + 18 : 90;
        ring.Location = new Point((w - ringSize) / 2, top);

        int cy = ring.Bottom + 20;
        startBtn.Location = new Point((w - startBtn.Width) / 2, cy);
        resetBtn.Location = new Point(startBtn.Left - 58, cy + 3);
        skipBtn.Location = new Point(startBtn.Right + 12, cy + 3);
        taskLine.SetBounds(20, cy + 66, w - 40, 26);
    }

    void TitleBar_Paint(object? sender, PaintEventArgs e)
    {
        // başlık çubuğunun altına ince bir çizgi
        using var pen = new Pen(Color.FromArgb(14, 255, 255, 255));
        e.Graphics.DrawLine(pen, 20, titleBar.Height - 1, titleBar.Width - 20, titleBar.Height - 1);
    }

    Point dragOffset;
    void TitleBar_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        dragging = true;
        dragOffset = PointToScreen(e.Location);
        dragOffset.Offset(-Location.X, -Location.Y);
    }

    // =====================================================================
    //  OLAYLAR
    // =====================================================================
    void WireEvents()
    {
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Space && !(ActiveControl is TextBox) && !(ActiveControl is NumericUpDown))
            { Toggle(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.R && !(ActiveControl is TextBox)) ResetTimer();
            else if (e.KeyCode == Keys.Escape) Close();
        };

        FormClosing += (_, _) =>
        {
            s.WindowX = Location.X;
            s.WindowY = Location.Y;
            Save();
        };
    }

    void SettingChanged()
    {
        Save();
        if (!running && mode != null) { remaining = ModeSeconds(mode); }
        RefreshRing();
    }

    // =====================================================================
    //  ZAMANLAYICI
    // =====================================================================
    int ModeSeconds(string m) => m switch
    {
        "short" => s.Settings.Short * 60,
        "long" => s.Settings.Long * 60,
        _ => s.Settings.Focus * 60
    };

    void Toggle()
    {
        if (running) Pause(); else StartTimer();
    }

    void StartTimer()
    {
        if (remaining <= 0) remaining = ModeSeconds(mode);
        running = true;
        endAt = DateTime.Now.AddSeconds(remaining);
        tick.Start();
        RefreshRing();
    }

    void Pause()
    {
        running = false;
        tick.Stop();
        remaining = Math.Max(0, (int)Math.Round((endAt - DateTime.Now).TotalSeconds));
        RefreshRing();
    }

    void ResetTimer()
    {
        Pause();
        remaining = ModeSeconds(mode);
        RefreshRing();
    }

    void Skip()
    {
        Pause();
        if (mode == "focus")
            SwitchMode(s.Cycle >= s.Settings.LongEvery - 1 ? "long" : "short", false);
        else
            SwitchMode("focus", false);
    }

    void SwitchMode(string m, bool autostart)
    {
        Pause();
        mode = m;
        remaining = ModeSeconds(m);
        RefreshRing();
        if (autostart) StartTimer();
    }

    void OnTick()
    {
        int left = (int)Math.Round((endAt - DateTime.Now).TotalSeconds);
        if (left < 0) left = 0;
        if (left != remaining) { remaining = left; RefreshRing(); }
        if (left <= 0) Complete();
    }

    void Complete()
    {
        running = false;
        tick.Stop();
        remaining = 0;

        var active = s.Tasks.FirstOrDefault(t => t.Id == s.ActiveTask);

        if (mode == "focus")
        {
            if (s.Day != AppState.TodayKey()) { s.Day = AppState.TodayKey(); s.CompletedToday = 0; s.History.Clear(); }
            s.CompletedToday++;
            s.TotalSessions++;
            s.TotalMinutes += s.Settings.Focus;
            s.Cycle = (s.Cycle + 1) % s.Settings.LongEvery;
            if (active != null) active.Pomos++;
            s.History.Insert(0, new SessionRecord
            {
                At = DateTime.Now,
                Mode = "focus",
                Minutes = s.Settings.Focus,
                Label = active?.Label ?? "Serbest odak"
            });
            TrimHistory();
            Save();
            if (s.Settings.Sound) Chime.Play(true);
            ShowToast($"Odak tamam! {s.Settings.Focus} dakika kaydedildi 🎉");

            string next = s.Cycle == 0 ? "long" : "short";
            if (s.Settings.AutoNext) SwitchMode(next, true);
            else { mode = next; remaining = ModeSeconds(next); }
        }
        else
        {
            s.History.Insert(0, new SessionRecord
            {
                At = DateTime.Now,
                Mode = mode,
                Minutes = mode == "long" ? s.Settings.Long : s.Settings.Short,
                Label = mode == "long" ? "Uzun mola" : "Kısa mola"
            });
            TrimHistory();
            Save();
            if (s.Settings.Sound) Chime.Play(false);
            ShowToast("Mola bitti, odaklanma zamanı ☕");
            if (s.Settings.AutoNext) SwitchMode("focus", true);
            else { mode = "focus"; remaining = ModeSeconds("focus"); }
        }
        RefreshAll();
    }

    void TrimHistory()
    {
        s.History = s.History.OrderByDescending(h => h.At).Take(60).ToList();
    }

    // =====================================================================
    //  ÇİZİM / YENİLEME
    // =====================================================================
    void RefreshRing()
    {
        var total = ModeSeconds(mode);
        ring.TotalSeconds = Math.Max(1, total);
        ring.RemainingSeconds = remaining;
        ring.RingColor = mode == "focus" ? Pal.Accent : Pal.Break;
        ring.Phase = mode == "focus" ? "ODAK ZAMANI" : mode == "short" ? "KISA MOLA" : "UZUN MOLA";
        ring.Dots = s.Cycle;
        ring.DotsTotal = s.Settings.LongEvery;
        ring.Invalidate();

        hero.GlowColor = ring.RingColor;
        hero.Invalidate();

        startBtn.Text = running ? "Duraklat" : (remaining < total ? "Devam et" : "Başlat");

        foreach (var b in modeButtons)
        {
            bool act = (string)b.Tag! == mode;
            b.BackColor = act ? Gfx.Mix(Pal.Panel, Color.White, 0.11f) : Pal.Panel;
            b.ForeColor = act ? Pal.Text : Pal.Muted;
            b.Invalidate();
        }

        var t = s.Tasks.FirstOrDefault(x => x.Id == s.ActiveTask);
        taskLine.Text = t != null ? $"Çalışıyorsun:  {t.Label}" : "Bir görev seç ya da yenisini ekle";
        taskLine.ForeColor = t != null ? Pal.Text : Pal.Muted;

        Text = $"{remaining / 60:00}:{remaining % 60:00} - {ring.Phase} - Odak";
        UpdateTray();
    }

    void RefreshAll()
    {
        statToday.Value = s.CompletedToday.ToString();
        statTotal.Value = s.TotalSessions.ToString();
        statMin.Value = s.TotalMinutes.ToString();
        statToday.Invalidate(); statTotal.Invalidate(); statMin.Invalidate();
        RefreshTasks();
        RefreshHistory();
        RefreshRing();
    }

    void RefreshTasks()
    {
        taskFlow.SuspendLayout();
        taskFlow.Controls.Clear();
        if (s.Tasks.Count == 0)
        {
            var empty = new Label
            {
                Text = "Henüz görev yok — yukarıdan ekle.",
                ForeColor = Pal.Dim,
                Font = Fonts.Get(9f),
                BackColor = Pal.Panel,
                Height = 34,
                TextAlign = ContentAlignment.MiddleCenter
            };
            taskFlow.Controls.Add(empty);
        }
        else
        {
            foreach (var t in s.Tasks)
            {
                var row = new TaskRow(t) { IsActive = t.Id == s.ActiveTask };
                row.ToggleDone += x =>
                {
                    x.Done = !x.Done;
                    if (x.Done && s.ActiveTask == x.Id) s.ActiveTask = s.Tasks.FirstOrDefault(y => !y.Done)?.Id;
                    Save(); RefreshTasks(); RefreshRing();
                };
                row.SelectTask += x =>
                {
                    s.ActiveTask = s.ActiveTask == x.Id ? null : x.Id;
                    if (s.ActiveTask != null) x.Done = false;
                    Save(); RefreshTasks(); RefreshRing();
                };
                row.DeleteTask += x =>
                {
                    s.Tasks.Remove(x);
                    if (s.ActiveTask == x.Id) s.ActiveTask = s.Tasks.FirstOrDefault(y => !y.Done)?.Id;
                    Save(); RefreshTasks(); RefreshRing();
                };
                taskFlow.Controls.Add(row);
            }
        }
        taskFlow.ResumeLayout();
        TrimTaskRows();
        ResizeRows();

        int open = s.Tasks.Count(t => !t.Done);
        taskMeta.Text = $"{open}/{s.Tasks.Count} açık";
        taskMeta.Invalidate();
    }

    void TrimTaskRows()
    {
        int avail = taskCardBox.Height;
        int y = 0;
        foreach (Control c in taskFlow.Controls)
        {
            int h = c is Label ? 34 : 38;
            if (y + h > avail) { c.Visible = false; continue; }
            c.Visible = true; y += h + 5;
        }
    }

    void TrimHistoryRows()
    {
        int avail = historyCardBox.Height;
        int y = 0;
        foreach (Control c in historyFlow.Controls)
        {
            int h = 28;
            if (y + h > avail) { c.Visible = false; continue; }
            c.Visible = true; y += h + 4;
        }
    }

    static void DisableHorizontalScroll(ScrollableControl c)
    {
        c.HorizontalScroll.Visible = false;
        c.HorizontalScroll.Enabled = false;
        c.Layout += (_, _) => { if (c.HorizontalScroll.Visible) c.HorizontalScroll.Visible = false; };
    }

    void ResizeRows()
    {
        if (taskFlow == null || historyFlow == null) return;
        int w = taskFlow.ClientSize.Width;
        if (w <= 0) return;
        foreach (Control c in taskFlow.Controls) c.Width = w - 2;
        foreach (Control c in historyFlow.Controls) c.Width = Math.Max(40, historyFlow.ClientSize.Width - 2);
        if (toast != null) toast.Left = (ClientSize.Width - toast.Width) / 2;
    }

    void RefreshHistory()
    {
        historyFlow.SuspendLayout();
        historyFlow.Controls.Clear();
        if (s.History.Count == 0)
        {
            historyFlow.Controls.Add(new Label
            {
                Text = "Bugün henüz seans yok.",
                ForeColor = Pal.Dim,
                Font = Fonts.Get(9f),
                BackColor = Pal.Panel,
                Height = 30,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 200
            });
        }
        else
        {
            foreach (var h in s.History.Take(30))
            {
                string icon = h.Mode == "focus" ? "●" : "○";
                historyFlow.Controls.Add(new HistoryRow($"{h.At:HH:mm}  {icon}  {h.Label}", $"{h.Minutes} dk"));
            }
        }
        historyFlow.ResumeLayout();
        TrimHistoryRows();
        ResizeRows();

        int focusCount = s.History.Count(h => h.Mode == "focus");
        historyMeta.Text = $"{focusCount} seans";
        historyMeta.Invalidate();
    }

    void AddTask()
    {
        var label = taskInput.Box.Text.Trim();
        if (label.Length == 0) return;
        var id = "t" + DateTime.Now.Ticks.ToString("x");
        s.Tasks.Insert(0, new TaskItem { Id = id, Label = label });
        s.ActiveTask ??= id;
        taskInput.Box.Clear();
        Save();
        RefreshTasks();
        RefreshRing();
    }

    void Save() => s.Save();

    void ShowToast(string msg)
    {
        toast.Text = msg;
        toast.Width = Math.Max(280, TextRenderer.MeasureText(msg, Fonts.Get(9.5f)).Width + 56);
        toast.Left = (ClientSize.Width - toast.Width) / 2;
        toast.Top = ClientSize.Height - toast.Height - 26;
        toast.Visible = true;
        toast.Invalidate();
        toastTimer.Stop();
        toastTimer.Start();
        clock.Stop();
        clock.Start();
    }

    // =====================================================================
    //  SİSTEM TEPMESİ: kenardan boyutlandırma
    // =====================================================================
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
        {
            var p = PointToClient(new Point((short)(long)m.LParam, (short)((long)m.LParam >> 16)));
            bool left = p.X <= ResizeBorder, right = p.X >= ClientSize.Width - ResizeBorder;
            bool top = p.Y <= ResizeBorder, bottom = p.Y >= ClientSize.Height - ResizeBorder;
            int hit = 0;
            if (left && top) hit = HTTOPLEFT;
            else if (right && top) hit = HTTOPRIGHT;
            else if (left && bottom) hit = HTBOTTOMLEFT;
            else if (right && bottom) hit = HTBOTTOMRIGHT;
            else if (left) hit = HTLEFT;
            else if (right) hit = HTRIGHT;
            else if (top) hit = HTTOP;
            else if (bottom) hit = HTBOTTOM;
            if (hit != 0) { m.Result = (IntPtr)hit; return; }
        }
        base.WndProc(ref m);
    }

    void UpdateTray() { }
}
