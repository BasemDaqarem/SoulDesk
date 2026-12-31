using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

/// <summary>Her menu, the tray icon, the mood panel, the settings window and its pages, and starting with Windows.</summary>
sealed partial class Azusa {
    // ------------------------------------------------------------------ menu, tray, panel

    ContextMenuStrip menu;
    ToolStripMenuItem moodLine;         // the line of the menu that opens and closes the mood panel
    NotifyIcon tray;
    MoodPanel panel;

    /// <summary>The list of the menu a clip stands in: 0 everyday, 1 joy and play, 2 work, 3 quiet and sad, 4 the match, 5 and 6 the short movements.</summary>
    internal static int Kind(int clip) {
        if (clip > Act.Files) {
            int from = Act.Source(clip);
            return clip > Act.GreetBrief && (from == Act.Error || from == Act.Scold || from == Act.Think || from == Act.Bored || from == Act.Faces) ? 6 : 5;
        }
        switch (clip) {
            case Act.Celebrate: case Act.Heart: case Act.Greet: case Act.Dance: case Act.Joke: case Act.Pat: case Act.Cheer: case Act.Laugh: case Act.Glad:
            case Act.Victory: case Act.Thrilled: case Act.Sweets: case Act.Butterfly: return 1;
            case Act.Work: case Act.Think: case Act.Error: case Act.Copy: case Act.Paste: case Act.Read: case Act.Watch: return 2;
            case Act.Scold: case Act.Bored: case Act.Sleep: case Act.Wake: case Act.Shy: case Act.Longing: case Act.Drowsy: case Act.Faces: case Act.Folded: case Act.Sorrow: return 3;
            case Act.Fight: return 4;
        }
        return clip >= Act.Flashed ? 4 : 0;
    }

    void BuildMenu() {
        // Her face is cut out of a film the first time the menu is opened, and kept (the settings window uses the same one).
        var list = new PetMenu(() => faceArt ?? (faceArt = SettingsWindow.Portrait(clips[Act.Greet], 256, scratch)), () => MoodPanel.Word(mind, Working, asleep));
        menu = list;
        moodLine = list.Add(Tongue.T("لوحة المزاج"), PetMenu.Heart, delegate { TogglePanel(moodLine); });

        // Fifty clips and thirty short movements in one list would not fit on the screen, and nobody finds anything in it: by kind.
        ToolStripMenuItem actions = list.Add(Tongue.T("الحركات"), PetMenu.Star, null);
        string[] kinds = { "يومية", "فرح ولعب", "عمل وتركيز", "هدوء وحزن", "League of Legends", "لمحات مرحة", "لمحات هادئة" };
        var lists = new ToolStripMenuItem[kinds.Length];
        for (int i = 0; i < kinds.Length; i++) { lists[i] = new ToolStripMenuItem(Tongue.T(kinds[i])); actions.DropDownItems.Add(lists[i]); if (i == 4) actions.DropDownItems.Add(new ToolStripSeparator()); }
        for (int i = 1; i <= Act.Count; i++) {
            int k = i;
            if (k == Act.Drag) continue;
            lists[Kind(k)].DropDownItems.Add(Tongue.Cap(Act.Names[k]), null, delegate { asleep = false; Play(k, null); if (k == Act.Sleep) sleptAt = clock.ElapsedMilliseconds; });
        }
        foreach (ToolStripMenuItem one in lists) list.Dress(one);
        list.Dress(actions);

        list.Add(Tongue.T("الإعدادات…"), PetMenu.Gear, delegate { ShowSettings(); });
        list.Add(Tongue.English ? "العربية" : "English", PetMenu.Globe, delegate { SetLanguage(!Tongue.English); });        // the other one, in its own words: found by someone who cannot read this one
        menu.Items.Add(new ToolStripSeparator());
        Option(list, Tongue.T("إيقاف مؤقت"), PetMenu.Pause, () => paused, v => { paused = v; if (pacer != null) pacer.Now(); });
        list.Add(Tongue.T("إغلاق"), PetMenu.Leave, delegate { Close(); });
    }

    static void Option(PetMenu list, string label, int drawing, Func<bool> read, Action<bool> write) {
        ToolStripMenuItem item = list.Add(label, drawing, null);
        item.CheckOnClick = true;
        item.Click += delegate { write(item.Checked); };
        list.Opening += delegate { item.Checked = read(); };
    }

    // ------------------------------------------------------------------ the settings window

    SettingsWindow prefs;
    static readonly int[] sizeSteps = { 300, 420, DefaultHeight, 720, 900, MaxHeight };

    void Changed() { SaveState(); if (pacer != null) pacer.Now(); }

    void SetPersonality(int k) {
        mind.Select(k);
        long t = clock.ElapsedMilliseconds;
        EndScene(t);
        string words; int first = SceneBegin(t, out words);
        Play(first, words);
    }

    static readonly string[] natures = {
        "متوازنة في كل شيء: تفرح وتزعل باعتدال، وتتعب بعد نحو ساعتين من العمل.",
        "هادئة وسريعة الخجل: الفشل يؤلمها أكثر، وتصبر على النقر أقل. قلّما تغضب.",
        "مزاجها عالٍ بطبعه، تنسى الزعل بسرعة، تملّ سريعاً إن لم يحدث شيء، وتتحمّل العمل أطول قليلاً.",
        "هادئة ودافئة: قلّما تنزعج، وتردّ على التربيت بقلب.",
        "مزاجها أدنى بطبعه: تنزعج بسرعة ويطول زعلها، وتلوم المهام الفاشلة.",
        "تتحمّل العمل أطول من غيرها وتنام أبكر، ولا تملّ بسهولة.",
        "تتعب أسرع من غيرها، تسهر أطول، وتغفو سريعاً إن تُركت وحدها." };
    readonly Dictionary<int, Bitmap> shots = new Dictionary<int, Bitmap>();
    Bitmap[] tileArt; Bitmap faceArt;

    Bitmap Shot(int act) {
        Bitmap shot;
        if (shots.TryGetValue(act, out shot)) return shot;
        shot = SettingsWindow.Picture(clips[act], act == Act.Idle ? 0 : clips[act].Count / 2, 520, scratch);
        shots[act] = shot;
        return shot;
    }

    /// <summary>How she is right now, drawn on the first page of the settings: her picture, the feeling in a word, why, what helps, and the levels behind it.</summary>
    void DrawState(Graphics g, RectangleF box, float s) {
        var m = new Flip(box);
        int feeling = mind.Feeling;
        int[] pose = { Act.Idle, Act.Glad, Act.Cheer, Act.Bored, Act.Sit, Act.Error, Act.Bored, Act.Scold };
        int act = asleep ? Act.Sleep : Working ? Act.Work : Watching ? Act.Watch : pose[feeling];
        using (var rtl = new StringFormat(Tongue.Flow))
        using (var one = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
        using (var far = new StringFormat(StringFormatFlags.NoWrap) { Alignment = Tongue.English ? StringAlignment.Far : StringAlignment.Near })
        using (var ink = new SolidBrush(Look.Ink)) using (var soft = new SolidBrush(SettingsWindow.Soft)) using (var deep = new SolidBrush(SettingsWindow.Deep))
        using (var edge = new Pen(SettingsWindow.Line, 1)) {
            // Her picture, in the pose of the moment.
            var stage = new RectangleF(box.X, box.Y, 190 * s, box.Height);
            using (var shape = Look.Rounded(m.Of(stage), 16 * s)) {
                using (var fill = new System.Drawing.Drawing2D.LinearGradientBrush(m.Of(stage), Color.FromArgb(254, 236, 241), Color.FromArgb(249, 214, 224), 90f)) g.FillPath(fill, shape);
                Bitmap shot = null;
                try { shot = Shot(act); } catch (Exception error) { Log.Write("settings picture", error); }
                if (shot != null) {
                    float zoom = Math.Min((stage.Width - 10 * s) / shot.Width, (stage.Height - 14 * s) / shot.Height), pw = shot.Width * zoom, ph = shot.Height * zoom;
                    System.Drawing.Drawing2D.GraphicsState before = g.Save();
                    g.SetClip(shape, System.Drawing.Drawing2D.CombineMode.Intersect);
                    g.DrawImage(shot, m.Of(new RectangleF(stage.X + (stage.Width - pw) / 2, stage.Bottom - ph, pw, ph)));
                    g.Restore(before);
                }
            }
            // The feeling and its reason.
            var card = new RectangleF(stage.Right + 14 * s, box.Y, box.Right - stage.Right - 14 * s, box.Height);
            using (var fill = new SolidBrush(SettingsWindow.Card)) using (var shape = Look.Rounded(m.Of(card), 16 * s)) { g.FillPath(fill, shape); g.DrawPath(edge, shape); }
            float left = card.X + 20 * s, width = card.Width - 40 * s, y = card.Y + 16 * s;
            using (var small = SettingsWindow.Face(12.5f, FontStyle.Regular, s)) using (var big = SettingsWindow.Face(25, FontStyle.Bold, s)) using (var body = SettingsWindow.Face(13.5f, FontStyle.Regular, s))
            using (var bold = SettingsWindow.Face(13, FontStyle.Bold, s)) using (var tiny = SettingsWindow.Face(11.5f, FontStyle.Regular, s)) {
                g.DrawString(Tongue.T("تشعر الآن"), small, soft, m.Of(new RectangleF(left, y, width, 18 * s)), one);
                g.DrawString(MoodPanel.Word(mind, Working, asleep), big, ink, m.Of(new RectangleF(left, y + 18 * s, width, 36 * s)), one);
                g.DrawString(mind.Why(), body, soft, m.Of(new RectangleF(left, y + 58 * s, width, 20 * s)), one);
                g.DrawString(Tongue.T("ما يساعدها:") + " " + mind.Help(), body, deep, m.Of(new RectangleF(left, y + 80 * s, width, 20 * s)), one);
                y += 112 * s;
                g.DrawLine(edge, m.Of(left), y, m.Of(left + width), y);
                y += 12 * s;
                // The levels, three to a column.
                float gap = 22 * s, column = (width - gap) / 2;
                for (int i = 0; i < Mind.Levels; i++) {
                    float x = left + (i < 3 ? column + gap : 0), top = y + (i % 3) * 40 * s;
                    int value = mind.Get(i), trend = mind.Trend(i);
                    g.DrawString(Tongue.T(Mind.LevelNames[i]), bold, ink, m.Of(new RectangleF(x, top, column, 18 * s)), one);
                    using (var tint = new SolidBrush(Shade(Look.Levels[i])))
                        g.DrawString(value + "%" + (trend > 0 ? " \u2191" : trend < 0 ? " \u2193" : ""), bold, tint, m.Of(new RectangleF(x, top, column, 18 * s)), far);
                    var track = new RectangleF(x, top + 23 * s, column, 7 * s);
                    using (var back = new SolidBrush(Color.FromArgb(243, 234, 238))) using (var path = Look.Rounded(m.Of(track), 3.5f * s)) g.FillPath(back, path);
                    float fill = Math.Max(7 * s, column * value / 100f);
                    if (value > 0) using (var tint = new SolidBrush(Look.Levels[i])) using (var path = Look.Rounded(m.Of(new RectangleF(track.Right - fill, track.Y, fill, track.Height)), 3.5f * s)) g.FillPath(tint, path);
                }
                y += 3 * 40 * s + 2 * s;
                g.DrawLine(edge, m.Of(left), y, m.Of(left + width), y);
                y += 10 * s;
                double echo = mind.Echo;
                string energy = asleep ? Tongue.T("الطاقة تعود وهي نائمة") : Tongue.T("الطاقة") + " " + mind.EnergyNote();
                g.DrawString(energy + (Math.Abs(echo) >= 1 ? "   ·   " + Tongue.T("أثر أمس:") + " " + Tongue.T(echo > 0 ? "يوم جميل" : "يوم صعب") : ""), tiny, soft, m.Of(new RectangleF(left, y, width, 18 * s)), one);
                g.DrawString(mind.CauseCount > 0 ? Tongue.T("آخر ما أثّر فيها:") + " " + mind.CauseText(0) : Tongue.T("لم يحدث شيء بعد منذ تشغيلها"), tiny, soft, m.Of(new RectangleF(left, y + 20 * s, width, 18 * s)), one);
            }
        }
    }

    /// <summary>The top of the page about her: her picture waving, and who she is in a few lines.</summary>
    void DrawHello(Graphics g, RectangleF box, float s) {
        var m = new Flip(box);
        using (var rtl = new StringFormat(Tongue.Flow))
        using (var one = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
        using (var ink = new SolidBrush(Look.Ink)) using (var soft = new SolidBrush(SettingsWindow.Soft)) using (var deep = new SolidBrush(SettingsWindow.Deep)) {
            using (var shape = Look.Rounded(m.Of(box), 16 * s)) {
                using (var fill = new System.Drawing.Drawing2D.LinearGradientBrush(m.Of(box), Color.FromArgb(254, 238, 243), Color.FromArgb(250, 220, 229), 0f)) g.FillPath(fill, shape);
                Bitmap shot = null;
                try {
                    if (!shots.TryGetValue(-Act.Greet, out shot)) { shot = SettingsWindow.Picture(clips[Act.Greet], 86, 520, scratch); shots[-Act.Greet] = shot; }
                } catch (Exception error) { Log.Write("settings picture", error); }
                if (shot != null) {
                    float zoom = (box.Height * 1.55f) / shot.Height, pw = shot.Width * zoom, ph = shot.Height * zoom;      // from the waist up: the wave and the smile
                    System.Drawing.Drawing2D.GraphicsState before = g.Save();
                    g.SetClip(shape, System.Drawing.Drawing2D.CombineMode.Intersect);
                    g.DrawImage(shot, m.Of(new RectangleF(box.X + 14 * s, box.Y + 8 * s, pw, ph)));
                    g.Restore(before);
                }
            }
            float left = box.X + 210 * s, width = box.Right - 24 * s - left;
            using (var big = SettingsWindow.Face(23, FontStyle.Bold, s)) using (var body = SettingsWindow.Face(13.5f, FontStyle.Regular, s)) using (var small = SettingsWindow.Face(12.5f, FontStyle.Bold, s)) {
                g.DrawString(Tongue.T("أهلاً، أنا أزوسا"), big, ink, m.Of(new RectangleF(left, box.Y + 22 * s, width, 34 * s)), one);
                g.DrawString(Tongue.T("رفيقتك على سطح المكتب. أعيش في زاوية شاشتك، لي مزاج وطاقة وطبع، وأنتبه لما تفعله: أعمل حين تعمل، أشاهد حين تشاهد، وأفرح حين تنجز."),
                    body, soft, m.Of(new RectangleF(left, box.Y + 62 * s, width, 66 * s)), rtl);
                g.DrawString(Tongue.T("لا أقرأ ما تكتبه ولا أرسل شيئاً إلى الإنترنت."), small, deep, m.Of(new RectangleF(left, box.Bottom - 38 * s, width, 20 * s)), one);
            }
        }
    }

    static readonly string[][] offers = {
        new[] { "تعمل معك", "تجلس على لابتوبها ما دام Claude Code أو Codex يعمل أو أنت تكتب، تحتفل عند انتهاء المهمة، وتنبّهك حين يسألك المساعد وينتظر جوابك." },
        new[] { "تشاهد وتسمع معك", "فيديو بملء الشاشة: تجلس بالفشار وتتابع. موسيقى: ترقص. مباراة League of Legends: تتدرّب بسيفها وتتفاعل مع القتل والفوز والخسارة." },
        new[] { "تنتبه لجهازك", "تنسخ وتلصق معك، تقرأ حين تفتح PDF أو Word، وتعلّق على الشاحن وانقطاع الشبكة والسماعات وانتهاء التنزيل." },
        new[] { "تهتم بك", "ترحّب بك حسب الوقت، تفرح برجوعك، تذكّرك بالاستراحة بعد عمل طويل، تنبّهك إن سهرت، وتهنّئك في عيد ميلادك والمناسبات." },
        new[] { "لها حياتها", "حين لا يحدث شيء تحكي قصصاً صغيرة حسب مزاجها: تتمشّى، تلاحق فراشة، تشرب قهوة، تقرأ. وإن تركتها تملّ ثم تجلس ثم تنام." },
        new[] { "تشعر بما تفعله بها", "ثمانية مشاعر وطاقة تتغيّر مع يومك. التربيت والمسح يفرحانها، والنقر الكثير والهزّ والرمي القوي يزعجانها. وسبعة طباع تختار منها." } };

    /// <summary>What she does, as six cards in two columns.</summary>
    void DrawOffers(Graphics g, RectangleF box, float s) {
        var m = new Flip(box);
        float gap = 12 * s, wide = (box.Width - gap) / 2, tall = (box.Height - 2 * gap) / 3;
        using (var rtl = new StringFormat(Tongue.Flow))
        using (var one = new StringFormat(Tongue.Flow | StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
        using (var ink = new SolidBrush(Look.Ink)) using (var soft = new SolidBrush(SettingsWindow.Soft)) using (var edge = new Pen(SettingsWindow.Line, 1))
        using (var bold = SettingsWindow.Face(14.5f, FontStyle.Bold, s)) using (var body = SettingsWindow.Face(12.5f, FontStyle.Regular, s)) {
            for (int i = 0; i < offers.Length; i++) {
                var card = new RectangleF(box.Right - (i % 2 + 1) * wide - (i % 2) * gap, box.Y + (i / 2) * (tall + gap), wide, tall);
                using (var fill = new SolidBrush(SettingsWindow.Card)) using (var shape = Look.Rounded(m.Of(card), 14 * s)) { g.FillPath(fill, shape); g.DrawPath(edge, shape); }
                using (var dot = new SolidBrush(Look.Levels[i])) g.FillEllipse(dot, m.Of(new RectangleF(card.Right - 26 * s, card.Y + 20 * s, 10 * s, 10 * s)));
                g.DrawString(Tongue.T(offers[i][0]), bold, ink, m.Of(new RectangleF(card.X + 16 * s, card.Y + 13 * s, card.Width - 48 * s, 24 * s)), one);
                g.DrawString(Tongue.T(offers[i][1]), body, soft, m.Of(new RectangleF(card.X + 16 * s, card.Y + 40 * s, card.Width - 32 * s, tall - 46 * s)), rtl);
            }
        }
    }

    static Color Shade(Color c) { return Color.FromArgb((int)(c.R * .72), (int)(c.G * .72), (int)(c.B * .72)); }       // a level's colour, dark enough to read as text on white

    void ToCorner(bool rightSide) {
        Rectangle area = (homeSaved ? Screen.FromRectangle(home) : Screen.FromControl(this)).WorkingArea;
        if (homeSaved) home.Location = new Point(rightSide ? area.Right - home.Width - 24 : area.Left + 24, area.Bottom - home.Height);      // beside a film: it is her own place that moves, for afterwards
        else { Location = new Point(rightSide ? area.Right - Width - 24 : area.Left + 24, area.Bottom - Height); Settle(); }
        Changed();
    }

    /// <summary>She was put somewhere by the program: a walk or a slide under way starts from here, instead of pulling her back.</summary>
    void Settle() { walkOrigin = Left; gliding = false; if (Act.IsWalk(clip) || clip == Act.Drag) Play(Rest(), null); }

    PrefPage[] SettingsPages() {
        // Decoded once and kept: opening the window again neither stalls her nor leaves pictures behind.
        if (tileArt == null) tileArt = new[] {
            SettingsWindow.Picture(clips[Act.Idle], 0, 420, scratch), SettingsWindow.Picture(clips[Act.Work], 60, 420, scratch),
            SettingsWindow.Picture(clips[Act.Watch], 100, 420, scratch), SettingsWindow.Picture(clips[Act.Fight], 60, 420, scratch) };
        Bitmap[] art = tileArt;
        Func<bool> reacting = () => events;
        return new[] {
            new PrefPage("حالها الآن", PrefPage.Heart, "كيف تشعر أزوسا في هذه اللحظة، ولماذا، وما الذي يغيّره.",
                Pref.Draw(322, DrawState),
                Pref.Group("كيف تتغيّر طاقتها"),
                Pref.Say("جلستك معها تأخذ نحو ثلث طاقتها في الساعة: عمل أو لعب أو مجرد وجودك. غياب دقائق يعيد القليل فقط (نحو نقطة كل 3 دقائق)؛ الذي يعيدها استراحة حقيقية: قفل الشاشة، أو ترك الجهاز نصف ساعة، أو إغلاق البرنامج."),
                Pref.Do("لوحة المزاج", "نافذة صغيرة تبقى ظاهرة بجانبها", delegate { TogglePanel(moodLine); }),
                Pref.Do("ابدأ مزاجها من جديد", "يعيد المزاج والطاقة إلى البداية، وتبقى الأُلفة", delegate { mind.Settle(); Changed(); })) { Living = true },
            new PrefPage("تعرّف عليها", PrefPage.Star, "من هي أزوسا، وما الذي تفعله معك.",
                Pref.Draw(176, DrawHello),
                Pref.Do("اسمها", "سمِّها كما تحب", AskName),
                Pref.Group("ما تقدّمه"),
                Pref.Draw(324, DrawOffers),
                Pref.Group("كيف تتعامل معها"),
                Pref.Say("نقرة: تردّ عليك.  نقرتان: قلب.  ثلاث نقرات: تلعب معك.  مسح على رأسها بالفأرة: تهدأ وتفرح.  ضغطة طويلة: تتضايق وتطلب أن تتركها."),
                Pref.Say("سحب أفقي: تمشي معك.  سحب للأعلى: تحملها وتضعها حيث تشاء.  أفلتها ويدك مسرعة: تطير وترتدّ عن حافة الشاشة. رمية خفيفة تسلّيها؛ الهزّ والسحب العنيف والرمي القوي يدوّخانها ويزعجانها."),
                Pref.Say("الزر الأيمن عليها أو على أيقونتها بجانب الساعة: القائمة. نقرتان على الأيقونة تعيدانها إلى زاوية الشاشة.")),
            new PrefPage("التركيز", PrefPage.Target, "قد يعمل Claude، ويشتغل فيلم، وتبدأ مباراة في الوقت نفسه. اختر مع من تبقى أزوسا حينها.",
                Pref.Pictures(null,
                    new[] { "تلقائي", "Claude و Codex", "الفيلم", "اللعبة" },
                    new[] { "اللعبة، ثم الفيلم، ثم المساعد", "تبقى على لابتوبها تتابع الشغل", "تبقى جالسة تشاهد معك", "تبقى تتدرّب بسيفها" },
                    art, () => focus, k => { SetFocus(k); Changed(); }),
                Pref.Say("هذا يحدّد ما تفعله بين الأحداث فقط. طلب موافقة من Claude، أو خطأ، أو قتل في المباراة يقاطعها دائماً ثم تعود إلى اختيارك."),
                Pref.Group("ما تتابعه"),
                Pref.Toggle("Claude Code و Codex", "تجلس على لابتوبها ما دام مساعد يعمل، وتحتفل حين ينتهي", () => link, v => { link = v; Changed(); }),
                Pref.Toggle("الفيديو بملء الشاشة", "يوتيوب أو مشغّل فيديو: تجلس في الزاوية وتشاهد معك", () => film, v => { film = v; Changed(); }),
                Pref.Toggle("مباريات League of Legends", "تتدرّب بسيفها وتتفاعل مع القتل والموت والفوز", () => evGame, v => { evGame = v; SetEvents(events); Changed(); }).When(reacting)),
            new PrefPage("المساعدون", PrefPage.Chat, "ما تفعله حين يعمل Claude Code أو Codex على جهازك.",
                Pref.Toggle("تتابع Claude Code و Codex", "تفكّر عند بدء المهمة، تعمل معها، وتحتفل عند انتهائها", () => link, v => { link = v; Changed(); }),
                Pref.Toggle("إشعار فوري من Claude Code", "تنبّهك حالما يطلب موافقة أو يسألك، دون انتظار", () => hook, v => { SetHook(v); Changed(); }).When(() => link),
                Pref.Group("ما الذي ستراه"),
                Pref.Say("بدء مهمة: تفكّر ثم تجلس على لابتوبها.  انتهاء المهمة: احتفال، وكل ثالث مهمة رقصة النصر (تشير للأعلى ثم تنحني)، وكل خامس مهمة رقصة، ومع المهام المتتالية فرحة أهدأ حتى لا تتكرّر.  فشل: تأسف، ومع تكرار الفشل تنزعج.  سؤال في منتصف العمل: تلوّح لك ثم تجلس على الرف تنتظر جوابك وتذكّرك كل دقيقة ونصف."),
                Pref.Say("في Codex تتابع محادثتك أنت فقط: المحادثات الجانبية التي يفتحها Codex لنفسه للمراجعة لا تُحسب مهمة، فلا تحتفل قبل أن ينتهي عملك فعلاً."),
                Pref.Say("تقرأ من ملفات المساعدين نوع الحدث (بدأ، انتهى، ينتظر) واسم الأداة المستخدمة (مثل Edit أو Bash) فقط. لا تقرأ ما تكتبه لهم ولا ما يردّون به.")),
            new PrefPage("الشخصية", PrefPage.Face, "طبعها يحدّد ما تميل إليه حين تكون وحدها، وكيف تردّ عليك، وكم تتحمّل.",
                Pref.Among("الطبع", Mind.Personalities, () => mind.Personality, k => { SetPersonality(k); Changed(); }),
                Pref.Say(() => Tongue.T(Mind.Personalities[mind.Personality]) + ": " + Tongue.T(natures[mind.Personality])),
                Pref.Group("حضورها"),
                Pref.Among("النشاط", new[] { "نشيطة", "متوسطة", "هادئة" }, () => pace, k => { SetPace(k, clock.ElapsedMilliseconds); Changed(); }).With("كم مرة تفعل شيئاً من نفسها"),
                Pref.Toggle("تتصرّف من نفسها", "قصص قصيرة حسب مزاجها حين لا يحدث شيء: فراشة، كتاب، مرآة، رقصة النصر…", () => auto, v => { auto = v; Changed(); }),
                Pref.Toggle("تتكلّم", "فقاعات كلام قصيرة فوق رأسها", () => speech, v => { speech = v; if (!v) bubble.Dismiss(); Changed(); })),
            new PrefPage("المظهر", PrefPage.Frame, "حجمها ومكانها على الشاشة. يمكنك أيضاً سحبها بالفأرة إلى أي مكان.",
                Pref.Among("الحجم", new[] { "صغير", "وسط", "عادي", "كبير", "كبير جداً", "الأصلي" }, SizeStep, k => { ChooseHeight(sizeSteps[k]); Changed(); }).With("الأصلي هو حجم المقاطع كما صُنعت، وهو الأوضح"),
                Pref.Do("الزاوية اليمنى", "تعود إلى أسفل يمين الشاشة", delegate { ToCorner(true); }),
                Pref.Do("الزاوية اليسرى", "تنتقل إلى أسفل يسار الشاشة", delegate { ToCorner(false); }),
                Pref.Group("مع ملء الشاشة"),
                Pref.Toggle("تختفي مع ملء الشاشة", "في الألعاب والعروض حتى لا تغطّي شيئاً", () => quiet, v => { quiet = v; Changed(); }),
                Pref.Toggle("حركة أخف على البطارية", "إطارات أقل حين يعمل الجهاز على البطارية", () => saver, v => { saver = v; Changed(); })),
            new PrefPage("التفاعلات", PrefPage.Bolt, "ما تنتبه له حولك. أطفئ ما لا تريده، كلٌّ على حدة.",
                Pref.Toggle("ترقص مع الموسيقى", "وتشاهد معك الفيديو في نافذة عادية", () => music, v => { music = v; Changed(); }),
                Pref.Toggle("تذكّر بالاستراحة", "كوب قهوة بعد عمل متواصل", () => breaks, v => { breaks = v; Changed(); }),
                Pref.Among("بعد كم من العمل المتواصل", new[] { "30 دقيقة", "50 دقيقة", "75 دقيقة", "100 دقيقة" }, () => Math.Max(0, Array.IndexOf(breakSteps, breakEvery)), k => { breakEvery = breakSteps[k]; Changed(); }).When(() => breaks),
                Pref.Group("أحداث الجهاز"),
                Pref.Toggle("تتفاعل مع أحداث الجهاز", "المفتاح الرئيسي لكل ما تحته", () => events, v => { SetEvents(v); Changed(); }),
                Pref.Toggle("النسخ واللصق والقراءة", "تنسخ معك، تلصق معك، وتقرأ كتابها بجانبك ما دام ملف PDF أو Word مفتوحاً", () => evClip, v => { evClip = v; SetEvents(events); Changed(); }).When(reacting),
                Pref.Toggle("الكتابة", "تجلس تعمل بجانبك حين تكتب متواصلاً", () => evTyping, v => { evTyping = v; Changed(); }).When(reacting),
                Pref.Toggle("الشاحن والشبكة والأجهزة", "الشاحن، انقطاع الإنترنت، USB، السماعات، انتهاء تنزيل", () => evDevice, v => { evDevice = v; Changed(); }).When(reacting),
                Pref.Group("League of Legends"),
                Pref.Toggle("أحداث المباراة", "القتل والموت والأهداف والأبراج، القوس والجرعة والدرع، ورقصة النصر عند الفوز", () => evGame, v => { evGame = v; SetEvents(events); Changed(); }).When(reacting),
                Pref.Toggle("زرّا Flash و Recall", "أثناء المباراة فقط: تمزح عند فلاش ضائع وترقص وأنت عائد للقاعدة. لا يُحفظ أي زر", () => evKeys, v => { evKeys = v; SetEvents(events); Changed(); }).When(() => events && evGame),
                Pref.Among("زر Flash", new[] { "تلقائي", "D", "F" }, () => flashChoice == GameKeys.D ? 1 : flashChoice == GameKeys.F ? 2 : 0, v => { flashChoice = v == 1 ? GameKeys.D : v == 2 ? GameKeys.F : 0; SetEvents(events); Changed(); }).When(() => events && evGame && evKeys),
                Pref.Group("مناسبات"),
                Pref.Do("عيد ميلادي…", "اليوم الذي تهنّئك فيه", delegate { AskBirthday(); Occasion(); })),
            new PrefPage("النظام", PrefPage.Gear, "اللغة والتشغيل والإيقاف.",
                Pref.Among("اللغة", new[] { "العربية", "English" }, () => Tongue.English ? 1 : 0, k => SetLanguage(k == 1)).With("لغة القائمة والإعدادات ولوحة المزاج. كلامها في الفقاعات بالإنجليزية دائماً."),
                Pref.Toggle("تبدأ مع ويندوز", "تظهر تلقائياً بعد تسجيل الدخول", Autostart, v => { SetAutostart(v); }),
                Pref.Toggle("إيقاف مؤقت", "تقف مكانها دون حركة ولا تفاعل", () => paused, v => { paused = v; if (pacer != null) pacer.Now(); }),
                Pref.Do("مجلد البرنامج", "الإعدادات وملف السجل azusa.log", delegate {
                    try { System.Diagnostics.Process.Start(AppDomain.CurrentDomain.BaseDirectory); } catch (Exception error) { Log.Write("folder", error); }
                }),
                Pref.Do("إغلاق أزوسا", "مزاجها يُحفظ، ووقت الإغلاق يُحسب لها راحة", delegate { Close(); })),
            new PrefPage("الخصوصية", PrefPage.Shield, "ما تنظر إليه أزوسا على جهازك، وما لا تنظر إليه أبداً.",
                Pref.Group("لوحة المفاتيح"),
                Pref.Say("ترصد اختصارات النسخ والقص واللصق فقط: يمرّر ويندوز إليها كل ضغطة لهذا الغرض، فتتجاهل غيرها في لحظتها. وتعرف أنك تكتب من توقيت آخر إدخال، لا من المفاتيح. لا تقرأ ما تكتبه، ولا تحفظه، ولا ترسله. إطفاء «النسخ واللصق والقراءة» في صفحة التفاعلات يزيل رصد المفاتيح كلياً، وإطفاء «الكتابة» يوقف ملاحظة أنك تكتب؛ ويبقى توقيت آخر إدخال مستعملاً لتعرف هل أنت موجود."),
                Pref.Say("في مباراة League of Legends، وما دامت المباراة جارية فقط، تسأل ويندوز عن زرّين: الزر الذي عليه الفلاش (D أو F) وزر B. تحفظ في الذاكرة وقت آخر ضغطة لكل منهما حتى تنتهي المباراة، ولا شيء غير ذلك. إطفاء «زرّا Flash و Recall» في صفحة التفاعلات يوقف ذلك كلياً."),
                Pref.Group("الحافظة"),
                Pref.Say("تعرف أن شيئاً نُسخ وهل هو نص أو صورة لتختار ردّها. لا تفتح محتواه ولا تحفظه ولا ترسله."),
                Pref.Group("النوافذ"),
                Pref.Say("تقرأ اسم البرنامج الذي أمامك (أو مشغّل الفيديو الذي يملأ الشاشة) وعنوان نافذته لتعرف نوعه فقط: متصفح، مشغّل فيديو، لعبة، مكالمة، مستند. لا تسجّل العناوين."),
                Pref.Group("الصوت والتنزيلات"),
                Pref.Say("تعرف هل يصدر صوت وكم علوّه، ولا تسمع الصوت نفسه ولا تسجّله. وتعرف من اسم الملف في مجلد التنزيلات أن تنزيلاً اكتمل، ولا تفتح الملف ولا تحفظ اسمه."),
                Pref.Group("Claude Code و Codex"),
                Pref.Say("تقرأ من ملفاتهما نوع الحدث وتوقيته واسم الأداة المستخدمة (مثل Edit أو Bash) فقط. محادثاتك وعملك لا تُقرأ."),
                Pref.Say("«إشعار فوري من Claude Code» يضيف سطراً واحداً إلى إعدادات Claude Code نفسه حتى يخبرها حين ينتظر موافقتك، ويزول بإطفائه أو بإزالة أزوسا."),
                Pref.Group("الإنترنت"),
                Pref.Say("لا ترسل أزوسا شيئاً إلى الإنترنت. الاتصال الوحيد محلي على جهازك نفسه: مع League of Legends أثناء المباراة لمعرفة أحداثها."),
                Pref.Group("ما يُحفظ"),
                Pref.Say("بجانب البرنامج: ملف الإعدادات (خياراتك، مكانها، اسمها، مزاجها، عدد أيامكما معاً، عيد ميلادك إن كتبته)، وملف سجل للأخطاء التقنية، وملف إشارة صغير من Claude Code حين يطلب موافقتك. لا عناوين نوافذ ولا مفاتيح ولا محتوى حافظة في أيٍّ منها. وما دام «إشعار فوري من Claude Code» مفعّلاً تبقى نسخة من ملف إعداداته بجانبه (settings.json.azusa-backup)، وتُحذف بإطفائه أو بإزالة أزوسا.")) };
    }

    int SizeStep() {
        int best = 0, height = homeSaved ? home.Height : Height;
        for (int i = 1; i < sizeSteps.Length; i++) if (Math.Abs(sizeSteps[i] - height) < Math.Abs(sizeSteps[best] - height)) best = i;
        return best;
    }

    SettingsWindow MakeSettings() {
        if (faceArt == null) faceArt = SettingsWindow.Portrait(clips[Act.Greet], 256, scratch);
        return new SettingsWindow(SettingsPages(), faceArt,
            () => Tongue.T(Mind.Personalities[mind.Personality]) + (Tongue.English ? ", " : "، ") + Mind.Together(days),
            () => MoodPanel.Word(mind, Working, asleep), () => settings.Losing, tray != null ? tray.Icon : null);
    }

    void ShowSettings() {
        if (prefs != null && !prefs.IsDisposed) { prefs.Activate(); return; }
        try {
            prefs = MakeSettings();
            prefs.Show();
            prefs.Activate();
        } catch (Exception error) { Log.Write("settings", error); }
    }

    void ShowMenu() {
        Native.SetForegroundWindow(Handle);     // so the menu closes when the user clicks elsewhere
        // Beside her, not over her: on the side of the pointer if there is room on the screen, else on the other.
        Point at = Cursor.Position;
        Rectangle area = Screen.FromPoint(at).WorkingArea;
        Size size = menu.GetPreferredSize(Size.Empty);
        int middle = Left + anchorX, half = Width * 3 / 10, gap = (int)(8 * Look.Scale());
        int right = middle + half + gap, left = middle - half - gap - size.Width;
        bool fitsRight = right + size.Width <= area.Right, fitsLeft = left >= area.Left;
        int x = fitsRight && (at.X >= middle || !fitsLeft) ? right : fitsLeft ? left : at.X;
        int y = Math.Max(area.Top, Math.Min(at.Y - size.Height / 3, area.Bottom - size.Height));
        menu.Show(new Point(x, y), ToolStripDropDownDirection.BelowRight);
    }

    void TogglePanel(ToolStripMenuItem item) {
        if (panel != null && !panel.IsDisposed) { panel.Close(); return; }
        panel = new MoodPanel(mind, days);
        item.Checked = true;
        panel.FormClosed += delegate { item.Checked = false; };
        Rectangle area = Screen.FromControl(this).WorkingArea;
        int x = Right + panel.Width < area.Right ? Right : Left - panel.Width;
        panel.Location = new Point(Math.Max(area.Left, x), Math.Max(area.Top, Bottom - panel.Height));
        panel.Show(this);
    }

    void RefreshPanel() {
        if (panel == null || panel.IsDisposed) return;
        panel.Working = Working; panel.Asleep = asleep;
        // What the panel says she leans to is what she then does: the story on screen, or the kind the next one will be.
        int leaning = scene != null ? scene.Family : Working ? mind.Best(true) : mind.Leaning(clock.ElapsedMilliseconds, WalkWhere() != Act.Idle);
        panel.Leaning = leaning < 0 ? mind.Best(false) : leaning;
        panel.Story = scene != null ? scene.Arabic : null;
        panel.Invalidate();
    }

    /// <summary>A tray icon made from her own face, with the same menu.</summary>
    void MakeTrayIcon() {
        try {
            const int w = 256, h = 384, side = 76;
            Frame f = clips[Act.Idle].Read(0, w, h, scratch);
            using (var face = new Bitmap(64, 64, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) {
                unsafe {
                    fixed (byte* p = f.Pixels)
                        using (var whole = new Bitmap(f.W, f.H, f.W * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, (IntPtr)p))
                        using (var g = Graphics.FromImage(face)) {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.DrawImage(whole, new Rectangle(0, 0, 64, 64), new Rectangle(f.HeadX - side / 2 - f.X, f.Top - 6 - f.Y, side, side), GraphicsUnit.Pixel);
                        }
                }
                IntPtr handle = face.GetHicon();
                tray = new NotifyIcon { Icon = (Icon)Icon.FromHandle(handle).Clone(), Text = Tongue.Name, Visible = true, ContextMenuStrip = menu };
                Native.DestroyIcon(handle);
            }
            // A double click brings her back to the corner of the main screen, wherever she was left.
            tray.DoubleClick += delegate {
                if (homeSaved) { Rectangle main = Screen.PrimaryScreen.WorkingArea; home.Location = new Point(main.Right - home.Width - 24, main.Bottom - home.Height); Changed(); return; }      // beside a film it is her own place that moves, for afterwards
                Rectangle area = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(area.Right - Width - 24, area.Bottom - Height);
                Settle();
                Play(Act.Greet, null);
            };
        } catch (Exception error) { Log.Write("tray", error); }
    }

    // ------------------------------------------------------------------ her language and her name

    void SetLanguage(bool english) {
        if (Tongue.English == english) return;
        settings.Set("language", english ? "en" : "ar");
        Tongue.English = english;
        settings.Save();
        Reworded();
    }

    /// <summary>The menu and the windows are made anew with the words of now: after another language or another name.</summary>
    void Reworded() {
        // Not at once: this is asked for from inside the very menu or window that is to go.
        BeginInvoke((Action)delegate {
            try {
                ContextMenuStrip old = menu;
                BuildMenu();
                if (tray != null) { tray.ContextMenuStrip = menu; tray.Text = Tongue.Name; }
                if (panel != null && !panel.IsDisposed) { panel.Close(); TogglePanel(moodLine); }
                if (prefs != null && !prefs.IsDisposed) {
                    int page = prefs.Page; Point at = prefs.Location;
                    prefs.Close();
                    ShowSettings();
                    if (prefs != null && !prefs.IsDisposed) { prefs.Location = at; prefs.Page = page; prefs.Invalidate(); }
                }
                if (old != null) old.Dispose();          // last: the open panel still knew its own line in it
            } catch (Exception error) { Log.Write("reworded", error); }
        });
    }

    /// <summary>A small window for the name the user wants to call her by.</summary>
    void AskName() {
        using (var form = new Form {
            Text = Tongue.T("اسمها"), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterScreen, TopMost = true,
            AutoScaleMode = AutoScaleMode.Dpi, AutoScaleDimensions = new SizeF(96, 96), ClientSize = new Size(320, 110), RightToLeft = Tongue.Side, RightToLeftLayout = !Tongue.English, Font = new Font("Segoe UI", 10f) }) {
            var box = new TextBox { Text = Tongue.Name, MaxLength = Tongue.LongestName, Location = new Point(20, 18), Width = 280 };
            var save = new Button { Text = Tongue.T("حفظ"), DialogResult = DialogResult.OK, Location = new Point(20, 62), Size = new Size(280, 32) };
            form.Controls.Add(box); form.Controls.Add(save);
            form.AcceptButton = save;
            if (form.ShowDialog() == DialogResult.OK && Tongue.Clean(box.Text) != null) Rename(box.Text);         // left empty, she keeps the name she has
        }
    }

    internal void Rename(string name) {
        string was = Tongue.Name;
        Tongue.Call(name);
        settings.Set("name", Tongue.Renamed ? Tongue.Name : "");
        settings.Save();
        if (Tongue.Name == was) return;
        Reworded();
        Tell("renamed");
    }

    // ------------------------------------------------------------------ start with Windows

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "SoulDesk";

    static bool Autostart() {
        try { using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return key != null && key.GetValue(RunName) != null; }
        catch (System.Security.SecurityException) { return false; }
    }

    static void SetAutostart(bool on) {
        try {
            using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) {
                if (on) key.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                else key.DeleteValue(RunName, false);
            }
        } catch (System.Security.SecurityException) { } catch (UnauthorizedAccessException) { }
    }
}
