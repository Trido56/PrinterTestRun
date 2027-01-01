using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PrinterTestRun
{
    static class AppInfo
    {
        public static Icon GetAppIcon()
        {
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");

                if (File.Exists(iconPath)) return new Icon(iconPath);
            }
            catch { }
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            return SystemIcons.Application;
        }

        public const string Name = "Printer test run 1.0";
        public const string CurrentVersion = "1.0";
        public const string RepoOwner = "Trido56";
        public const string RepoName = "PrinterTestRun";
        public const string DonateUrl = "https://www.donationalerts.com/r/trido";

        public static string DataDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrinterTestRun"); }
        }

        // Склонение: "4 дня", "3 дня", "30 дней", "1 день"
        public static string RuDaysWord(int n)
        {
            int a = n % 10, b = n % 100;
            if (a == 1 && b != 11) return "\u0434\u0435\u043d\u044c";
            if (a >= 2 && a <= 4 && (b < 12 || b > 14)) return "\u0434\u043d\u044f";
            return "\u0434\u043d\u0435\u0439";
        }

        public static string RuDays(int n)
        {
            return n + " " + RuDaysWord(n);
        }
    }

    // ---------- Оформление и тексты уведомлений ----------
    static class NotifyStyle
    {
        // Текст сообщения с учётом формата бумаги из настроек
        public static string BodyText(Settings st)
        {
            string paper = st.PaperA4 ? "A4" : "A5";
            return "Рекомендуется напечатать тест-страницу, чтобы печатающая головка не засохла, а краска не загустела. "
                + "Печать выполняется на одном листе " + paper + " и расходует минимальное количество краски.";
        }

        // Картинка тест-страницы, вшитая в программу (ресурс testpage.png)
        public static Bitmap EmbeddedPreview()
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("testpage.png"))
                {
                    if (s != null) return new Bitmap(s);
                }
            }
            catch { }
            return null;
        }

        // Цвета темы
        public static Color Back(bool dark) { return dark ? Color.FromArgb(32, 34, 38) : Color.White; }
        public static Color Fore(bool dark) { return dark ? Color.FromArgb(232, 234, 237) : Color.FromArgb(25, 25, 25); }
        public static Color Header(bool dark) { return dark ? Color.FromArgb(22, 24, 28) : Color.FromArgb(30, 40, 64); }
        public static Color HeaderFore(bool dark) { return Color.White; }
        public static Color HeaderSub(bool dark) { return dark ? Color.FromArgb(150, 155, 165) : Color.FromArgb(150, 165, 195); }
        public static Color Accent { get { return Color.FromArgb(0, 122, 204); } }
        public static Color AccentDark { get { return Color.FromArgb(0, 96, 163); } }
        public static Color Muted(bool dark) { return dark ? Color.FromArgb(170, 174, 180) : Color.FromArgb(110, 110, 110); }
        public static Color ButtonFace(bool dark) { return dark ? Color.FromArgb(52, 55, 61) : SystemColors.Control; }
    }

    // ---------- Умный режим: интервал по названию принтера ----------
    static class PrinterRules
    {
        public static bool IsVirtual(string name)
        {
            string s = (name ?? "").ToLowerInvariant();
            return s.Contains("print to pdf") || s.Contains("onenote") || s.Contains("xps document")
                || s.Contains("fax") || s.Contains("microsoft printer") || s.Contains("microsoft print");
        }

        public static List<string> GetPrinters()
        {
            List<string> list = new List<string>();
            try
            {
                foreach (string p in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
                    if (!IsVirtual(p)) list.Add(p);
            }
            catch { }
            list.Sort(StringComparer.CurrentCultureIgnoreCase);
            return list;
        }

        public static string DefaultPrinter()
        {
            List<string> l = GetPrinters();
            if (l.Count > 0) return l[0];
            try { return System.Drawing.Printing.PrinterSettings.InstalledPrinters.Count > 0 ? System.Drawing.Printing.PrinterSettings.InstalledPrinters[0] : ""; }
            catch { return ""; }
        }

        static bool Has(string s, params string[] keys)
        {
            foreach (string k in keys) if (s.Contains(k)) return true;
            return false;
        }

        // Возвращает интервал в днях и объяснение
        public static int Suggest(string printerName, out string reason)
        {
            string s = (printerName ?? "").ToLowerInvariant();

            // 1. Лазер / тонер — краска не засыхает, тратить тонер на прогон незачем
            if (Has(s, "laser", "laserjet", "hl-", "hl2", "hl3", "ml-", "phaser", "magicolor",
                     "imageclass", "lbp", "mono", "workcentre", "xerox", "samsung ml", "eco pro"))
            {
                reason = "лазер (тонер не засыхает) — редкий контроль";
                return 30;
            }

            // 2. Баковая система / CISS (Epson L-серия, EcoTank, Megatank, Smart Tank)
            if (Has(s, "ecotank", "et-", "ink tank", "inktank", "megatank", "smarttank",
                     "supertank", "tank", "ciss") || System.Text.RegularExpressions.Regex.IsMatch(s, @"\bl\d{3,4}\b"))
            {
                reason = "баковая система — головка высыхает при простое, но краски мало, можно реже";
                return 4;
            }

            // 3. Обычный струйный с картриджами — густеет быстрее
            if (Has(s, "deskjet", "stylus", "expression", "pixma", "inkjet", "canon", "officejet", "deskjet"))
            {
                reason = "струйный с картриджами — краска густеет быстрее";
                return 3;
        }

            reason = "неизвестная модель — по умолчанию для струйного";
            return 4;
        }
    }

    // ---------- Настройки ----------
    class Settings
    {
        public string Printer = "";
        public bool Smart = true;
        public int IntervalDays = 4;
        public bool PaperA4 = true;
        public bool Autostart = true;
        public int PrintQuality = 0;        // 0 — Обычное (по умолчанию), 1 — Высокое, 2 — Черновик
        public bool DarkTheme = false;      // тема окна-напоминания: false — светлая, true — тёмная
        public bool NotifyMessage = false;  // способ уведомления: false — окно, true — сообщение
        public string Language = "ru";
        public DateTime LastPrint = DateTime.MinValue;
        public DateTime LastReminder = DateTime.MinValue;

        public static string FilePath
        {
            get { return Path.Combine(AppInfo.DataDir, "settings.txt"); }
        }

        public int CurrentInterval()
        {
            if (Smart) { string why; return PrinterRules.Suggest(Printer, out why); }
            return IntervalDays;
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string line in File.ReadAllLines(FilePath))
                    {
                        int i = line.IndexOf('=');
                        if (i < 1) continue;
                        string k = line.Substring(0, i).Trim();
                        string v = line.Substring(i + 1);
                        bool b; int n; DateTime d;
                        if (k == "printer") s.Printer = v;
                        else if (k == "smart" && bool.TryParse(v, out b)) s.Smart = b;
                        else if (k == "interval" && int.TryParse(v, out n)) s.IntervalDays = Math.Max(1, Math.Min(60, n));
                        else if (k == "paper" && bool.TryParse(v, out b)) s.PaperA4 = b;
                        else if (k == "quality" && int.TryParse(v, out n)) s.PrintQuality = Math.Max(0, Math.Min(2, n));
                        else if (k == "autostart" && bool.TryParse(v, out b)) s.Autostart = b;
                        else if (k == "lang") s.Language = v.Trim().ToLowerInvariant();
                        else if (k == "theme") s.DarkTheme = (v.Trim().ToLowerInvariant() == "dark");
                        else if (k == "notify") s.NotifyMessage = (v.Trim().ToLowerInvariant() == "message");
                        else if (k == "lastPrint" && DateTime.TryParse(v, null, System.Globalization.DateTimeStyles.RoundtripKind, out d)) s.LastPrint = d;
                        else if (k == "lastReminder" && DateTime.TryParse(v, null, System.Globalization.DateTimeStyles.RoundtripKind, out d)) s.LastReminder = d;
                    }
                }
            }
            catch { }

            if (s.LastPrint == DateTime.MinValue) s.LastPrint = DateTime.Now;
            if (string.IsNullOrEmpty(s.Printer)) s.Printer = PrinterRules.DefaultPrinter();
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppInfo.DataDir);
                List<string> lines = new List<string>();
                lines.Add("printer=" + Printer);
                lines.Add("smart=" + Smart.ToString().ToLowerInvariant());
                lines.Add("interval=" + IntervalDays);
                lines.Add("paper=" + (PaperA4 ? "true" : "false"));
                lines.Add("quality=" + PrintQuality);
                lines.Add("autostart=" + Autostart.ToString().ToLowerInvariant());
                lines.Add("lang=" + Language);
                lines.Add("theme=" + (DarkTheme ? "dark" : "light"));
                lines.Add("notify=" + (NotifyMessage ? "message" : "window"));
                lines.Add("lastPrint=" + LastPrint.ToString("o"));
                lines.Add("lastReminder=" + LastReminder.ToString("o"));
                File.WriteAllLines(FilePath, lines.ToArray(), System.Text.Encoding.UTF8);
            }
            catch { }
        }

        public static void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (k == null) return;
                    if (on) k.SetValue("PrinterTestRun", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("PrinterTestRun", false);
                }
            }
            catch { }
        }
    }

    // ---------- Тест-страница: всё на одном листе ----------
    static class TestPage
    {
        const float W = 1165f;   // A5 @ 200 dpi
        const float H = 1654f;
        const float M = 60f;
        const float CW = W - 2f * M;

        static readonly Color Cyan = Color.FromArgb(0, 165, 220);
        static readonly Color Magenta = Color.FromArgb(215, 0, 135);
        static readonly Color Yellow = Color.FromArgb(250, 225, 0);
        static readonly Color Key = Color.FromArgb(15, 15, 15);
        static readonly Color Red = Color.FromArgb(220, 35, 35);
        static readonly Color Green = Color.FromArgb(25, 150, 70);
        static readonly Color Blue = Color.FromArgb(95, 45, 175);
        static readonly Color Gray = Color.FromArgb(120, 120, 120);

        public static Bitmap Build(bool a4, string printerName, int intervalDays)
        {
            float scale = a4 ? 1.4143f : 1f;
            int w = (int)(W * scale);
            int h = (int)(H * scale);
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            bmp.SetResolution(200f, 200f);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.PageUnit = GraphicsUnit.Pixel;
                if (scale != 1f) g.ScaleTransform(scale, scale);
                DrawContent(g, printerName, intervalDays);
            }
            return bmp;
        }

        public static void SavePng(bool a4, string printerName, int intervalDays, string path)
        {
            using (Bitmap b = Build(a4, printerName, intervalDays))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                b.Save(path, ImageFormat.Png);
            }
        }

        static void Section(Graphics g, ref float y, string title)
        {
            y += 6;
            using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (Brush br = new SolidBrush(Key))
                g.DrawString(title, f, br, M, y);
            y += 32;
            using (Pen p = new Pen(Color.FromArgb(175, 175, 175), 1f))
                g.DrawLine(p, M, y, W - M, y);
            y += 10;
        }

        // «Гребёнка» nozzle check: тонкие штрихи со ступенчатым верхом
        static void Comb(Graphics g, float x, float y, float w, float h, Color c)
        {
            int lines = 24;
            float step = w / lines;
            using (Pen pen = new Pen(c, 2f))
            {
                for (int i = 0; i < lines; i++)
                {
                    float top = y + (i / 6) * 9f;
                    float bot = y + h - (i / 6) * 5f;
                    g.DrawLine(pen, x + i * step + step / 2f, top, x + i * step + step / 2f, bot);
                }
            }
        }

        static void DrawContent(Graphics g, string printerName, int intervalDays)
        {
            float y = M;

            // --- Шапка ---
            using (Font ft = new Font("Segoe UI", 22f, FontStyle.Bold))
                g.DrawString("PRINTER TEST RUN", ft, Brushes.Black, M, y);
            using (Font fs = new Font("Segoe UI", 9.5f))
            using (Brush br = new SolidBrush(Color.FromArgb(95, 95, 95)))
            {
                g.DrawString("Прогон печатающей головки \u00b7 nozzle check \u00b7 экономный тест", fs, br, M, y + 66);
                string right = (string.IsNullOrEmpty(printerName) ? "\u2014" : printerName)
                    + "\n\u041f\u0440\u043e\u0433\u043e\u043d: \u0440\u0430\u0437 \u0432 " + AppInfo.RuDays(intervalDays);
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Far;
                g.DrawString(right, fs, br, new RectangleF(W - M - 340f, y + 4f, 340f, 70f), sf);
            }
            y += 100;
            using (Pen p = new Pen(Color.FromArgb(40, 40, 40), 2f))
                g.DrawLine(p, M, y, W - M, y);
            y += 14;

            // --- 1. Nozzle check: 4 основных цвета ---
            Section(g, ref y, "1 \u00b7 \u041f\u0420\u041e\u0413\u041e\u041d \u0421\u041e\u041f\u0415\u041b (NOZZLE CHECK) \u2014 4 \u043e\u0441\u043d\u043e\u0432\u043d\u044b\u0445 \u0446\u0432\u0435\u0442\u0430");
            {
                float gap = 16f;
                float colW = (CW - 3f * gap) / 4f;
                string[] labels = { "C \u00b7 \u0446\u0438\u0430\u043d", "M \u00b7 \u043c\u0430\u0434\u0436\u0435\u043d\u0442\u0430", "Y \u00b7 \u0436\u0451\u043b\u0442\u044b\u0439", "K \u00b7 \u0447\u0451\u0440\u043d\u044b\u0439" };
                Color[] cols = { Cyan, Magenta, Yellow, Key };
                for (int i = 0; i < 4; i++)
                {
                    float x = M + i * (colW + gap);
                    Comb(g, x, y, colW, 118f, cols[i]);
                    using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (Brush br = new SolidBrush(cols[i]))
                        g.DrawString(labels[i], f, br, x, y + 124);
                }
                y += 118 + 40;
            }

            // --- 2. Составные цвета (не только 4 канала) ---
            Section(g, ref y, "2 \u00b7 \u0421\u041e\u0421\u0422\u0410\u0412\u041d\u042b\u0415 \u0426\u0412\u0415\u0422\u0410 \u2014 R, G, B \u0438 \u0441\u0435\u0440\u044b\u0439 (\u043d\u0435 \u0442\u043e\u043b\u044c\u043a\u043e 4 \u043a\u0430\u043d\u0430\u043b\u0430)");
            {
                float gap = 16f;
                float colW = (CW - 3f * gap) / 4f;
                string[] labels = { "R = M+Y", "G = C+Y", "B = C+M", "\u0441\u0435\u0440\u044b\u0439 = C+M+Y" };
                Color[] cols = { Red, Green, Blue, Gray };
                for (int i = 0; i < 4; i++)
                {
                    float x = M + i * (colW + gap);
                    Comb(g, x, y, colW, 118f, cols[i]);
                    using (Font f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (Brush br = new SolidBrush(cols[i]))
                        g.DrawString(labels[i], f, br, x, y + 124);
                }
                y += 118 + 40;
            }

            // --- 3. Цветные полосы ---
            Section(g, ref y, "3 \u00b7 \u0426\u0412\u0415\u0422\u041d\u042b\u0415 \u041f\u041e\u041b\u041e\u0421\u042b (CMYK + \u0441\u043e\u0441\u0442\u0430\u0432\u043d\u044b\u0435 \u043a\u043e\u043c\u0431\u0438\u043d\u0430\u0446\u0438\u0438)");
            {
                Color[] barCols = { Cyan, Magenta, Yellow, Key, Red, Green, Blue, Blue, Red, Green, Color.FromArgb(60, 60, 60), Color.FromArgb(160, 160, 160) };
                string[] barTxt = { "C", "M", "Y", "K", "R", "G", "B", "C+M", "M+Y", "C+Y", "C+M+Y", "50%" };
                int n = barCols.Length;
                float bw = (CW - (n - 1) * 4f) / n;
                for (int i = 0; i < n; i++)
                {
                    float x = M + i * (bw + 4f);
                    using (Brush br = new SolidBrush(barCols[i]))
                        g.FillRectangle(br, x, y, bw, 46f);
                    using (Font f = new Font("Segoe UI", 7f))
                    using (Brush br = new SolidBrush(Color.FromArgb(110, 110, 110)))
                        g.DrawString(barTxt[i], f, br, x, y + 49);
                }
                y += 46 + 24;
            }

            // --- 4. Градиенты ---
            Section(g, ref y, "4 \u00b7 \u0413\u0420\u0410\u0414\u0418\u0415\u041d\u0422\u042b \u2014 \u043b\u0451\u0433\u043a\u0430\u044f \u0437\u0430\u043b\u0438\u0432\u043a\u0430 \u0431\u0435\u0437 \u043f\u043e\u043b\u043e\u0441");
            {
                Color[] grad = { Cyan, Magenta, Yellow, Key, Color.FromArgb(140, 140, 140) };
                for (int i = 0; i < grad.Length; i++)
                {
                    RectangleF rect = new RectangleF(M, y, CW, 30f);
                    using (LinearGradientBrush br = new LinearGradientBrush(rect, grad[i], Color.White, LinearGradientMode.Horizontal))
                        g.FillRectangle(br, rect);
                    y += 42f;
                }
                y += 4f;
            }

            // --- 5. Тонкие линии ---
            Section(g, ref y, "5 \u00b7 \u0422\u041e\u041d\u041a\u0418\u0415 \u041b\u0418\u041d\u0418\u0418 \u2014 \u043a\u043e\u043d\u0442\u0440\u043e\u043b\u044c \u043f\u043e\u043b\u043e\u0441 \u0438 \u0437\u0430\u0441\u043e\u0440\u043e\u0432");
            {
                float half = (CW - 24f) / 2f;
                using (Font fc = new Font("Segoe UI", 7f))
                using (Brush br = new SolidBrush(Color.FromArgb(120, 120, 120)))
                {
                    g.DrawString("горизонтальные", fc, br, M, y);
                    g.DrawString("вертикальные", fc, br, M + half + 24f, y);
                }
                y += 24f;
                using (Pen pen = new Pen(Color.FromArgb(20, 20, 20), 1.2f))
                {
                    for (int i = 0; i < 10; i++)
                        g.DrawLine(pen, M, y + i * 7f, M + half, y + i * 7f);
                    float x0 = M + half + 24f;
                    int count = 34;
                    float st = half / count;
                    for (int i = 0; i <= count; i++)
                        g.DrawLine(pen, x0 + i * st, y, x0 + i * st, y + 63f);
                }
                y += 78f;

                using (Font fc = new Font("Segoe UI", 7f))
                using (Brush br = new SolidBrush(Color.FromArgb(120, 120, 120)))
                    g.DrawString("диагонали", fc, br, M, y);
                y += 24f;
                RectangleF band = new RectangleF(M, y, CW, 54f);
                g.SetClip(band);
                using (Pen pen = new Pen(Color.FromArgb(20, 20, 20), 1.2f))
                {
                    for (float x = M - 60f; x < M + CW + 60f; x += 14f)
                        g.DrawLine(pen, x, y + 54f, x + 54f, y);
                }
                g.ResetClip();
                y += 66f;

                using (Font fc = new Font("Segoe UI", 7f))
                using (Brush br = new SolidBrush(Color.FromArgb(120, 120, 120)))
                    g.DrawString("светло-серые линии — контроль лёгких тонов", fc, br, M, y);
                y += 24f;
                using (Pen pen = new Pen(Color.FromArgb(195, 195, 195), 2f))
                {
                    for (int i = 0; i < 7; i++)
                        g.DrawLine(pen, M, y + i * 7f, W - M, y + i * 7f);
                }
                y += 7 * 7 + 4;
            }

            // --- 6. Текст и геометрия ---
            Section(g, ref y, "6 \u00b7 \u0422\u0415\u041a\u0421\u0422 \u0418 \u0413\u0415\u041e\u041c\u0415\u0422\u0420\u0418\u042f \u2014 \u043c\u0435\u043b\u043a\u0438\u0435 \u0448\u0442\u0440\u0438\u0445\u0438");
            {
                using (Brush br = new SolidBrush(Key))
                {
                    using (Font f = new Font("Segoe UI", 10f))
                        g.DrawString("The quick brown fox jumps over the lazy dog \u2014 10 pt", f, br, M, y);
                    y += 32f;
                    using (Font f = new Font("Segoe UI", 8f))
                        g.DrawString("\u0421\u044a\u0435\u0448\u044c \u0436\u0435 \u0435\u0449\u0451 \u044d\u0442\u0438\u0445 \u043c\u044f\u0433\u043a\u0438\u0445 \u0444\u0440\u0430\u043d\u0446\u0443\u0437\u0441\u043a\u0438\u0445 \u0431\u0443\u043b\u043e\u043a \u2014 8 pt", f, br, M, y);
                    y += 26f;
                    using (Font f = new Font("Segoe UI", 6.5f))
                        g.DrawString("ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz 0123456789 \u2014 6.5 pt", f, br, M, y);
                    y += 24f;
                }
                // геометрия: перекрестье, круг, квадраты
                using (Pen pen = new Pen(Key, 1.5f))
                {
                    float gy = y + 6f;
                    g.DrawLine(pen, M, gy + 12f, M + 24f, gy + 12f);
                    g.DrawLine(pen, M + 12f, gy, M + 12f, gy + 24f);
                    g.DrawEllipse(pen, M + 40f, gy, 24f, 24f);
                    g.DrawRectangle(pen, M + 80f, gy, 24f, 24f);
                }
                Color[] sq = { Key, Cyan, Magenta, Yellow };
                for (int i = 0; i < 4; i++)
                    using (Brush br = new SolidBrush(sq[i]))
                        g.FillRectangle(br, M + 124f + i * 30f, y + 6f, 24f, 24f);
                y += 40f;
            }

            // --- Подвал ---
            using (Font f = new Font("Segoe UI", 7.5f))
            using (Brush br = new SolidBrush(Color.FromArgb(120, 120, 120)))
            {
                string footer = "\u041f\u0443\u0441\u0442\u044b\u0435 \u043b\u0438\u043d\u0438\u0438 \u0432 \u0440\u0430\u0437\u0434\u0435\u043b\u0430\u0445 1\u20132 = \u0437\u0430\u0431\u0438\u0442\u044b\u0435 \u0441\u043e\u043f\u043b\u0430 \u2192 \u043f\u0440\u043e\u0446\u0435\u0434\u0438\u0442\u0435 \u043e\u0447\u0438\u0441\u0442\u043a\u0443 \u0433\u043e\u043b\u043e\u0432\u043a\u0438 \u0432 \u0443\u0442\u0438\u043b\u0438\u0442\u0435 \u043f\u0440\u0438\u043d\u0442\u0435\u0440\u0430.";
                string footer2 = "\u041f\u0440\u043e\u0433\u043e\u043d \u0440\u0430\u0437 \u0432 " + AppInfo.RuDays(intervalDays) + " \u2014 \u043c\u0430\u043b\u0435\u043d\u044c\u043a\u0438\u0439 \u043b\u0438\u0441\u0442 \u0431\u0435\u0440\u0435\u0436\u0451\u0442 \u043a\u0440\u0430\u0441\u043a\u0443 \u0438 \u043d\u0435 \u0434\u0430\u0451\u0442 \u0433\u043e\u043b\u043e\u0432\u043a\u0435 \u0437\u0430\u0441\u043e\u0445\u043d\u0443\u0442\u044c.";
                g.DrawString(footer, f, br, M, H - M - 46f);
                g.DrawString(footer2, f, br, M, H - M - 22f);
            }
        }

        public static void Print(Settings st)
        {
            using (Bitmap bmp = Build(true, st.Printer, st.CurrentInterval()))
            using (PrintDocument doc = new PrintDocument())
            {
                if (!string.IsNullOrEmpty(st.Printer))
                    doc.PrinterSettings.PrinterName = st.Printer;
                if (!doc.PrinterSettings.IsValid)
                    throw new InvalidOperationException("\u041f\u0440\u0438\u043d\u0442\u0435\u0440 \u00ab" + st.Printer + "\u00bb \u043d\u0435 \u043d\u0430\u0439\u0434\u0435\u043d \u0438\u043b\u0438 \u043d\u0435\u0434\u043e\u0441\u0442\u0443\u043f\u0435\u043d.");

                doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
                doc.DefaultPageSettings.Landscape = false;
                doc.OriginAtMargins = false;

                try
                {
                    foreach (PaperSize ps in doc.PrinterSettings.PaperSizes)
                    {
                        if (ps.Kind == PaperKind.A4 ||
                            (ps.PaperName != null && ps.PaperName.IndexOf("A4", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            doc.DefaultPageSettings.PaperSize = ps;
                            break;
                        }
                    }
                }
                catch { }

                try
                {
                    PrinterResolutionKind resKind = PrinterResolutionKind.Medium;
                    if (st.PrintQuality == 1) resKind = PrinterResolutionKind.High;
                    else if (st.PrintQuality == 2) resKind = PrinterResolutionKind.Draft;

                    PrinterResolution chosenRes = null;
                    foreach (PrinterResolution pr in doc.PrinterSettings.PrinterResolutions)
                    {
                        if (pr.Kind == resKind)
                        {
                            chosenRes = pr;
                            break;
                        }
                    }
                    if (chosenRes != null)
                        doc.DefaultPageSettings.PrinterResolution = chosenRes;
                }
                catch { }

                Bitmap image = bmp;
                doc.PrintPage += delegate(object sender, PrintPageEventArgs e)
                {
                    Rectangle bounds = e.MarginBounds;
                    if (bounds.Width <= 0 || bounds.Height <= 0)
                        bounds = e.PageBounds;

                    float scale = Math.Min((float)bounds.Width / image.Width, (float)bounds.Height / image.Height);
                    float targetW = image.Width * scale;
                    float targetH = image.Height * scale;
                    float posX = bounds.X + (bounds.Width - targetW) / 2f;
                    float posY = bounds.Y + (bounds.Height - targetH) / 2f;

                    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    e.Graphics.DrawImage(image, posX, posY, targetW, targetH);
                    e.HasMorePages = false;
                };
                doc.Print();
            }
        }
    }

    // ---------- Точка входа ----------
    static class Program
    {
        public static bool OpenSettingsOnStart = false;

        [STAThread]
        static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && args[0] == "--settings") OpenSettingsOnStart = true;

            if (args != null && args.Length > 0 && args[0] == "--preview")
            {
                try
                {
                    Directory.CreateDirectory(AppInfo.DataDir);
                    Settings s = Settings.Load();
                    string outPath = args.Length > 1 ? args[1] : Path.Combine(AppInfo.DataDir, "test-page.png");
                    using (Bitmap b = TestPage.Build(s.PaperA4, s.Printer, s.CurrentInterval()))
                        b.Save(outPath, ImageFormat.Png);
                }
                catch { }
                return;
            }

            bool created;
            using (Mutex mutex = new Mutex(true, @"Local\PrinterTestRun_Mutex", out created))
            {
                if (!created)
                {
                    try
                    {
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(@"Local\PrinterTestRun_OpenSettings"))
                            ev.Set();
                    }
                    catch { }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (EventWaitHandle openSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\PrinterTestRun_OpenSettings"))
                {
                    TrayApp app = new TrayApp();
                    Thread listener = new Thread(delegate()
                    {
                        while (true)
                        {
                            try { openSignal.WaitOne(); }
                            catch { break; }
                            try
                            {
                                if (app.IsHandleCreated && !app.IsDisposed)
                                    app.BeginInvoke(new MethodInvoker(app.OpenSettings));
                            }
                            catch { break; }
                        }
                    });
                    listener.IsBackground = true;
                    listener.Start();
                    Application.Run(app);
                }
            }
        }
    }

    // ---------- Трей-приложение ----------
    class TrayApp : Form
    {
        NotifyIcon tray;
        System.Windows.Forms.Timer timer;
        bool isUpdating = false;
        public Settings settings;
        SettingsForm settingsForm;
        Form reminder;

        public TrayApp()
        {
            settings = Settings.Load();
            if (string.IsNullOrEmpty(settings.Language))
            {
                string culture = System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName.ToLowerInvariant();
                if (culture == "ru" || culture == "en" || culture == "de" || culture == "es" || culture == "fr" || culture == "zh")
                    settings.Language = culture;
                else
                    settings.Language = "en";
            }
            I18n.Lang = settings.Language;
            if (!File.Exists(Settings.FilePath)) settings.Save();
            if (settings.Autostart) Settings.SetAutostart(true);

            ShowInTaskbar = false;
            WindowState = FormWindowState.Minimized;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            Opacity = 0;

            Icon ico = null;
            try
            {
                string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");

                if (File.Exists(iconPath)) ico = new Icon(iconPath);
            }
            catch { }
            if (ico == null)
            {
                try { ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            }
            if (ico == null) ico = SystemIcons.Application;

            tray = new NotifyIcon();
            tray.Icon = AppInfo.GetAppIcon();
            tray.Text = AppInfo.Name;

            ContextMenuStrip menu = new ContextMenuStrip();
            tray.ContextMenuStrip = menu;
            RebuildMenu();
            tray.DoubleClick += delegate(object s, EventArgs e) { OpenSettings(); };
            tray.BalloonTipClicked += delegate(object s, EventArgs e) { OpenSettings(); };
            tray.Visible = true;

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 3000;
            timer.Tick += delegate(object s, EventArgs e)
            {
                timer.Interval = 15 * 60 * 1000;
                CheckDue();
            };
            timer.Start();

            UpdateTip();

            if (Program.OpenSettingsOnStart)
                Shown += delegate(object s, EventArgs e) { OpenSettings(); };
        }

        public int GetInterval()
        {
            return settings.CurrentInterval();
        }

        public void RebuildMenu()
        {
            if (tray.ContextMenuStrip == null) tray.ContextMenuStrip = new ContextMenuStrip();
            var menu = tray.ContextMenuStrip;
            menu.Items.Clear();
            menu.Items.Add(I18n.T("print"), null, delegate(object s, EventArgs e) { DoPrint(); });
            menu.Items.Add(I18n.T("show"), null, delegate(object s, EventArgs e) { OpenPreview(); });
            menu.Items.Add(I18n.T("settings"), null, delegate(object s, EventArgs e) { OpenSettings(); });
            menu.Items.Add(I18n.T("exit"), null, delegate(object s, EventArgs e) { ExitApp(); });
        }

        public void UpdateTip()
        {
            try
            {
                int iv = GetInterval();
                TimeSpan left = settings.LastPrint.AddDays(iv) - DateTime.Now;
                string t;
                if (left.TotalDays <= 0) t = "\u041f\u043e\u0440\u0430 \u043f\u0435\u0447\u0430\u0442\u0430\u0442\u044c \u0442\u0435\u0441\u0442!";
                else
                {
                    int d = (int)Math.Ceiling(left.TotalDays);
                    t = AppInfo.Name + ": \u0442\u0435\u0441\u0442 \u0447\u0435\u0440\u0435\u0437 " + AppInfo.RuDays(d);
                }
                tray.Text = t.Length > 63 ? t.Substring(0, 63) : t;
            }
            catch { }
        }

        void CheckDue()
        {
            try
            {
                int iv = GetInterval();
                TimeSpan left = settings.LastPrint.AddDays(iv) - DateTime.Now;
                if (left.TotalDays <= 0)
                {
                    if ((reminder == null || reminder.IsDisposed) &&
                        DateTime.Now - settings.LastReminder >= TimeSpan.FromHours(12))
                    {
                        settings.LastReminder = DateTime.Now;
                        settings.Save();
                        if (settings.NotifyMessage) reminder = new MessageWindow(this);
                        else reminder = new ReminderWindow(this);
                        reminder.Show();
                    }
                }
                UpdateTip();
            }
            catch { }
        }

        public void DoPrint()
        {
            try
            {
                TestPage.Print(settings);
                settings.LastPrint = DateTime.Now;
                settings.LastReminder = DateTime.MinValue;
                settings.Save();
                if (reminder != null && !reminder.IsDisposed) { reminder.Close(); reminder = null; }
                int iv = GetInterval();
                tray.ShowBalloonTip(6000, AppInfo.Name,
                    "\u0422\u0435\u0441\u0442-\u0441\u0442\u0440\u0430\u043d\u0438\u0446\u0430 \u043e\u0442\u043f\u0440\u0430\u0432\u043b\u0435\u043d\u0430 \u043d\u0430 \u043f\u0435\u0447\u0430\u0442\u044c. \u0421\u043b\u0435\u0434\u0443\u044e\u0449\u0438\u0439 \u043f\u0440\u043e\u0433\u043e\u043d \u0447\u0435\u0440\u0435\u0437 " + AppInfo.RuDays(iv) + ".",
                    ToolTipIcon.Info);
                UpdateTip();
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RefreshInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show("\u041d\u0435 \u0443\u0434\u0430\u043b\u043e\u0441\u044c \u043d\u0430\u043f\u0435\u0447\u0430\u0442\u0430\u0442\u044c:\n" + ex.Message,
                    AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void OpenPreview()
        {
            try
            {
                PreviewForm f = new PreviewForm(settings);
                f.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("\u041d\u0435 \u0443\u0434\u0430\u043b\u043e\u0441\u044c \u043e\u0442\u043a\u0440\u044b\u0442\u044c \u043a\u0430\u0440\u0442\u0438\u043d\u043a\u0443:\n" + ex.Message,
                    AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void OpenSettings()
        {
            try
            {
                if (settingsForm == null || settingsForm.IsDisposed)
                {
                    settingsForm = new SettingsForm(this);
                    settingsForm.Show();
                }
                settingsForm.WindowState = FormWindowState.Normal;
                settingsForm.Activate();
                settingsForm.BringToFront();
            }
            catch { }
        }

        void CheckForUpdatesBackground()
        {
            if (isUpdating) return;
            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                try
                {
                    Updater.CheckAndUpdate(AppInfo.CurrentVersion, false);
                }
                catch { }
            });
        }

        void ExitApp()
        {
            tray.Visible = false;
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && tray != null) tray.Dispose();
            base.Dispose(disposing);
        }
    }

    // ---------- База для окон уведомлений: поверх, без перехвата фокуса ----------
    abstract class NotifyWindow : Form
    {
        protected readonly TrayApp app;
        protected readonly bool dark;

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected NotifyWindow(TrayApp owner)
        {
            app = owner;
            dark = owner.settings.DarkTheme;
            Text = AppInfo.Name;
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Segoe UI", 9f);
            BackColor = NotifyStyle.Back(dark);
            ForeColor = NotifyStyle.Fore(dark);
            try { Icon = AppInfo.GetAppIcon(); } catch { }
        }

        // Центр экрана, на котором находится курсор
        protected void CenterOnCursor()
        {
            Screen sc = Screen.FromPoint(Cursor.Position);
            Rectangle wa = sc.WorkingArea;
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
        }

        protected Panel MakeHeader(int height, string title, string sub)
        {
            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = height;
            top.BackColor = NotifyStyle.Header(dark);
            Controls.Add(top);

            try
            {
                PictureBox pic = new PictureBox();
                pic.Image = SystemIcons.Warning.ToBitmap();
                pic.SizeMode = PictureBoxSizeMode.StretchImage;
                pic.Size = new Size(30, 30);
                pic.Location = new Point(16, 13);
                top.Controls.Add(pic);
            }
            catch { }

            Label t = new Label();
            t.Text = title;
            t.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            t.ForeColor = NotifyStyle.HeaderFore(dark);
            t.Location = new Point(56, 8);
            t.AutoSize = true;
            top.Controls.Add(t);

            Label s = new Label();
            s.Text = sub;
            s.Font = new Font("Segoe UI", 8.5f);
            s.ForeColor = NotifyStyle.HeaderSub(dark);
            s.Location = new Point(57, 33);
            s.AutoSize = true;
            top.Controls.Add(s);

            // кнопка «Скрыть» — сверху справа
            Button hide = new Button();
            hide.Text = "\u0421\u043a\u0440\u044b\u0442\u044c";
            hide.Size = new Size(72, 30);
            hide.Location = new Point(ClientSize.Width - 84, 13);
            hide.FlatStyle = FlatStyle.Flat;
            hide.FlatAppearance.BorderSize = 0;
            hide.BackColor = dark ? Color.FromArgb(48, 52, 60) : Color.FromArgb(60, 74, 100);
            hide.ForeColor = Color.White;
            hide.Font = new Font("Segoe UI", 9f);
            hide.Cursor = Cursors.Hand;
            hide.Click += delegate(object s2, EventArgs e2) { Close(); };
            top.Controls.Add(hide);

            return top;
        }

        protected Button AccentButton(string text, Point loc, Size size)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = loc;
            b.Size = size;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = NotifyStyle.Accent;
            b.ForeColor = Color.White;
            b.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            return b;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (thumbPic != null && thumbPic.Image != null)
            {
                Image im = thumbPic.Image;
                thumbPic.Image = null;
                im.Dispose();
            }
            base.OnFormClosed(e);
        }

        protected PictureBox thumbPic;
    }

    // ---------- Окно-напоминание: полноценное окно с кнопками ----------
    class ReminderWindow : NotifyWindow
    {
        public ReminderWindow(TrayApp owner)
            : base(owner)
        {
            ClientSize = new Size(470, 272);

            Panel top = MakeHeader(62,
                "\u0422\u0440\u0435\u0431\u0443\u0435\u0442\u0441\u044f \u043f\u0440\u043e\u0433\u043e\u043d \u043f\u0435\u0447\u0430\u0442\u0430\u044e\u0449\u0435\u0439 \u0433\u043e\u043b\u043e\u0432\u043a\u0438",
                "\u041d\u0430\u043f\u043e\u043c\u0438\u043d\u0430\u043d\u0438\u0435 \u043e\u0442 " + AppInfo.Name);
            top.BringToFront();

            Label msg = new Label();
            msg.Location = new Point(16, 74);
            msg.Size = new Size(326, 140);
            msg.Font = new Font("Segoe UI", 9f);
            msg.ForeColor = NotifyStyle.Fore(dark);
            msg.BackColor = NotifyStyle.Back(dark);
            msg.Text = NotifyStyle.BodyText(owner.settings);
            Controls.Add(msg);

            // картинка тест-страницы, вшитая в программу
            thumbPic = new PictureBox();
            thumbPic.Location = new Point(356, 74);
            thumbPic.Size = new Size(98, 139);
            thumbPic.SizeMode = PictureBoxSizeMode.Zoom;
            thumbPic.BorderStyle = BorderStyle.FixedSingle;
            thumbPic.BackColor = Color.White;
            try
            {
                Bitmap img = NotifyStyle.EmbeddedPreview();
                if (img != null) thumbPic.Image = img;
            }
            catch { }
            Controls.Add(thumbPic);

            Button bPrint = AccentButton("\u041d\u0430\u043f\u0435\u0447\u0430\u0442\u0430\u0442\u044c \u0441\u0435\u0439\u0447\u0430\u0441",
                new Point(16, 222), new Size(180, 34));
            bPrint.Click += delegate(object s, EventArgs e) { app.DoPrint(); };
            Controls.Add(bPrint);

            Button bLater = new Button();
            bLater.Text = "\u041d\u0430\u043f\u043e\u043c\u043d\u0438\u0442\u044c \u0447\u0435\u0440\u0435\u0437 12 \u0447\u0430\u0441\u043e\u0432";
            bLater.Location = new Point(206, 222);
            bLater.Size = new Size(180, 34);
            bLater.FlatStyle = FlatStyle.Flat;
            bLater.FlatAppearance.BorderSize = 1;
            bLater.BackColor = NotifyStyle.ButtonFace(dark);
            bLater.ForeColor = NotifyStyle.Fore(dark);
            bLater.Cursor = Cursors.Hand;
            bLater.Click += delegate(object s, EventArgs e)
            {
                app.settings.LastReminder = DateTime.Now;
                app.settings.Save();
                Close();
            };
            Controls.Add(bLater);

            CenterOnCursor();
        }
    }

    // ---------- Компактное «сообщение»: висит, пока не нажать «Скрыть» ----------
    class MessageWindow : NotifyWindow
    {
        public MessageWindow(TrayApp owner)
            : base(owner)
        {
            ClientSize = new Size(420, 216);

            Panel top = MakeHeader(56,
                "\u041d\u0430\u043f\u043e\u043c\u0438\u043d\u0430\u043d\u0438\u0435 \u043e \u043f\u0440\u043e\u0433\u043e\u043d\u0435",
                AppInfo.Name);
            top.BringToFront();

            Label msg = new Label();
            msg.Location = new Point(16, 66);
            msg.Size = new Size(388, 96);
            msg.Font = new Font("Segoe UI", 9f);
            msg.ForeColor = NotifyStyle.Fore(dark);
            msg.BackColor = NotifyStyle.Back(dark);
            msg.Text = NotifyStyle.BodyText(owner.settings);
            Controls.Add(msg);

            Button bPrint = AccentButton("\u041d\u0430\u043f\u0435\u0447\u0430\u0442\u0430\u0442\u044c \u0441\u0435\u0439\u0447\u0430\u0441",
                new Point(16, 168), new Size(180, 34));
            bPrint.Click += delegate(object s, EventArgs e) { app.DoPrint(); };
            Controls.Add(bPrint);

            CenterOnCursor();
        }
    }

    // ---------- Просмотр тест-страницы внутри программы ----------
    class PreviewForm : Form
    {
        Bitmap bmp;

        public PreviewForm(Settings st)
        {
            Text = "\u0422\u0435\u0441\u0442-\u0441\u0442\u0440\u0430\u043d\u0438\u0446\u0430 \u2014 " + AppInfo.Name;
            Font = new Font("Segoe UI", 9f);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            try { Icon = AppInfo.GetAppIcon(); } catch { }

            bmp = TestPage.Build(st.PaperA4, st.Printer, st.CurrentInterval());

            double sw = Screen.PrimaryScreen.WorkingArea.Width * 0.85;
            double sh = Screen.PrimaryScreen.WorkingArea.Height * 0.85;
            double k = Math.Min(sw / bmp.Width, sh / bmp.Height);
            if (k > 1) k = 1;
            ClientSize = new Size(Math.Max(320, (int)(bmp.Width * k)), Math.Max(320, (int)(bmp.Height * k)));

            PictureBox pb = new PictureBox();
            pb.Dock = DockStyle.Fill;
            pb.SizeMode = PictureBoxSizeMode.Zoom;
            pb.Image = bmp;
            pb.BackColor = Color.FromArgb(60, 60, 60);
            Controls.Add(pb);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (bmp != null)
            {
                bmp.Dispose();
                bmp = null;
            }
            base.OnFormClosed(e);
        }
    }

    // ---------- Окно настроек ----------
    class SettingsForm : Form
    {
        TrayApp app;
        ComboBox cmbPrinter;
        CheckBox chkSmart;
        NumericUpDown numInterval;
        Label lblSuggest;
        Label lblInfo;
        Label lblDays;
        CheckBox chkAutostart;
        ComboBox cmbPaper;
        ComboBox cmbQuality;
        ComboBox cmbLanguage;
        ComboBox cmbNotify;
        Button btnSave;
        Button btnClose;

        public SettingsForm(TrayApp owner)
        {
            app = owner;
            Settings st = owner.settings;

            Text = "\u041d\u0430\u0441\u0442\u0440\u043e\u0439\u043a\u0438 \u2014 " + AppInfo.Name;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(478, 510);
            ShowInTaskbar = true;

            try { Icon = AppInfo.GetAppIcon(); } catch { }

            Label l1 = new Label(); l1.Text = "\u041f\u0440\u0438\u043d\u0442\u0435\u0440:"; l1.Location = new Point(16, 18); l1.AutoSize = true;
            Controls.Add(l1);

            cmbPrinter = new ComboBox();
            cmbPrinter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPrinter.Location = new Point(96, 14);
            cmbPrinter.Size = new Size(366, 25);
            List<string> printers = PrinterRules.GetPrinters();
            foreach (string p in printers) cmbPrinter.Items.Add(p);
            int idx = printers.IndexOf(st.Printer);
            if (idx >= 0) cmbPrinter.SelectedIndex = idx;
            else if (cmbPrinter.Items.Count > 0) cmbPrinter.SelectedIndex = 0;
            cmbPrinter.SelectedIndexChanged += delegate(object s, EventArgs e) { UpdateSuggest(); };
            Controls.Add(cmbPrinter);

            lblSuggest = new Label();
            lblSuggest.Location = new Point(16, 46);
            lblSuggest.Size = new Size(446, 32);
            lblSuggest.ForeColor = Color.FromArgb(90, 90, 90);
            lblSuggest.Font = new Font("Segoe UI", 8.5f);
            Controls.Add(lblSuggest);

            chkSmart = new CheckBox();
            chkSmart.Text = "\u0423\u043c\u043d\u044b\u0439 \u0440\u0435\u0436\u0438\u043c \u2014 \u043f\u043e\u0434\u0431\u0438\u0440\u0430\u0442\u044c \u0438\u043d\u0442\u0435\u0440\u0432\u0430\u043b \u043f\u043e \u043d\u0430\u0437\u0432\u0430\u043d\u0438\u044e \u043f\u0440\u0438\u043d\u0442\u0435\u0440\u0430";
            chkSmart.Location = new Point(16, 84);
            chkSmart.AutoSize = true;
            chkSmart.Checked = st.Smart;
            chkSmart.CheckedChanged += delegate(object s, EventArgs e) { UpdateSuggest(); };
            Controls.Add(chkSmart);

            Label l2 = new Label(); l2.Text = "\u0418\u043d\u0442\u0435\u0440\u0432\u0430\u043b:"; l2.Location = new Point(16, 116); l2.AutoSize = true;
            Controls.Add(l2);
            numInterval = new NumericUpDown();
            numInterval.Location = new Point(96, 112);
            numInterval.Size = new Size(60, 24);
            numInterval.Minimum = 1; numInterval.Maximum = 60;
            numInterval.Value = st.IntervalDays;
            numInterval.Enabled = !st.Smart;
            numInterval.ValueChanged += delegate(object s, EventArgs e) { if (lblDays != null) lblDays.Text = AppInfo.RuDaysWord((int)numInterval.Value); };
            Controls.Add(numInterval);
            lblDays = new Label(); lblDays.Text = AppInfo.RuDaysWord((int)numInterval.Value); lblDays.Location = new Point(164, 116); lblDays.AutoSize = true;
            Controls.Add(lblDays);

            chkAutostart = new CheckBox();
            chkAutostart.Text = "\u0417\u0430\u043f\u0443\u0441\u043a\u0430\u0442\u044c \u043f\u0440\u0438 \u0432\u0445\u043e\u0434\u0435 \u0432 Windows";
            chkAutostart.Location = new Point(16, 144);
            chkAutostart.AutoSize = true;
            chkAutostart.Checked = st.Autostart;
            Controls.Add(chkAutostart);

            Label l4 = new Label(); l4.Text = "\u0424\u043e\u0440\u043c\u0430\u0442 \u0431\u0443\u043c\u0430\u0433\u0438:"; l4.Location = new Point(16, 176); l4.AutoSize = true;
            Controls.Add(l4);
            cmbPaper = new ComboBox();
            cmbPaper.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPaper.Location = new Point(124, 172);
            cmbPaper.Size = new Size(200, 25);
            cmbPaper.Items.Add("A5 (\u043c\u0430\u043b\u043e \u043a\u0440\u0430\u0441\u043a\u0438)");
            cmbPaper.Items.Add("A4");
            cmbPaper.SelectedIndex = st.PaperA4 ? 1 : 0;
            Controls.Add(cmbPaper);

            Label lQual = new Label(); lQual.Text = "\u041a\u0430\u0447\u0435\u0441\u0442\u0432\u043e \u043f\u0435\u0447\u0430\u0442\u0438:"; lQual.Location = new Point(16, 208); lQual.AutoSize = true;
            Controls.Add(lQual);
            cmbQuality = new ComboBox();
            cmbQuality.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbQuality.Location = new Point(124, 204);
            cmbQuality.Size = new Size(200, 25);
            cmbQuality.Items.Add("\u0421\u0442\u0430\u043d\u0434\u0430\u0440\u0442\u043d\u043e\u0435");
            cmbQuality.Items.Add("\u0412\u044b\u0441\u043e\u043a\u043e\u0435");
            cmbQuality.Items.Add("\u0427\u0435\u0440\u043d\u043e\u0432\u0438\u043a (\u044d\u043a\u043e\u043d\u043e\u043c\u0438\u044f \u0447\u0435\u0440\u043d\u0438\u043b)");
            cmbQuality.SelectedIndex = Math.Max(0, Math.Min(2, st.PrintQuality));
            Controls.Add(cmbQuality);

            Label lLang = new Label(); lLang.Text = "Язык / Language:"; lLang.Location = new Point(16, 240); lLang.AutoSize = true;
            Controls.Add(lLang);
            cmbLanguage = new ComboBox();
            cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLanguage.Location = new Point(140, 236);
            cmbLanguage.Size = new Size(184, 25);
            cmbLanguage.Items.Add("Русский (RU)");
            cmbLanguage.Items.Add("English (EN)");
            cmbLanguage.Items.Add("Deutsch (DE)");
            cmbLanguage.Items.Add("Español (ES)");
            cmbLanguage.Items.Add("Français (FR)");
            cmbLanguage.Items.Add("中文 (ZH)");
            string curLang = (st.Language ?? "ru").ToLowerInvariant();
            if (curLang == "en") cmbLanguage.SelectedIndex = 1;
            else if (curLang == "de") cmbLanguage.SelectedIndex = 2;
            else if (curLang == "es") cmbLanguage.SelectedIndex = 3;
            else if (curLang == "fr") cmbLanguage.SelectedIndex = 4;
            else if (curLang == "zh") cmbLanguage.SelectedIndex = 5;
            else cmbLanguage.SelectedIndex = 0;
            cmbLanguage.SelectedIndexChanged += delegate(object s, EventArgs e) { 
                string lang = "en";
                switch(cmbLanguage.SelectedIndex) {
                    case 0: lang = "ru"; break;
                    case 1: lang = "en"; break;
                    case 2: lang = "de"; break;
                    case 3: lang = "es"; break;
                    case 4: lang = "fr"; break;
                    case 5: lang = "zh"; break;
                }
                I18n.Lang = lang;
                app.RebuildMenu();
            };
            Controls.Add(cmbLanguage);


            Label l6 = new Label(); l6.Text = "\u0423\u0432\u0435\u0434\u043e\u043c\u043b\u0435\u043d\u0438\u0435:"; l6.Location = new Point(16, 272); l6.AutoSize = true;
            Controls.Add(l6);
            cmbNotify = new ComboBox();
            cmbNotify.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbNotify.Location = new Point(124, 268);
            cmbNotify.Size = new Size(260, 25);
            cmbNotify.Items.Add("\u041e\u043a\u043d\u043e \u0441 \u043f\u0440\u0435\u0434\u0443\u043f\u0440\u0435\u0436\u0434\u0435\u043d\u0438\u0435\u043c");
            cmbNotify.Items.Add("\u0421\u043e\u043e\u0431\u0449\u0435\u043d\u0438\u0435");
            cmbNotify.SelectedIndex = st.NotifyMessage ? 1 : 0;
            Controls.Add(cmbNotify);

            GroupBox grp = new GroupBox();
            grp.Text = "\u041f\u0435\u0447\u0430\u0442\u044c";
            grp.Location = new Point(16, 304);
            grp.Size = new Size(446, 116);
            Controls.Add(grp);

            Button btnPrint = new Button();
            btnPrint.Text = "\ud83d\udfe1 \u041d\u0430\u043f\u0435\u0447\u0430\u0442\u0430\u0442\u044c \u0442\u0435\u0441\u0442-\u0441\u0442\u0440\u0430\u043d\u0438\u0446\u0443";
            btnPrint.Location = new Point(14, 24);
            btnPrint.Size = new Size(250, 34);
            btnPrint.UseVisualStyleBackColor = true;
            btnPrint.Click += delegate(object s, EventArgs e) { app.DoPrint(); };
            grp.Controls.Add(btnPrint);

            Button btnPrev = new Button();
            btnPrev.Text = "\ud83d\udcc4 \u041e\u0442\u043a\u0440\u044b\u0442\u044c \u043a\u0430\u0440\u0442\u0438\u043d\u043a\u0443";
            btnPrev.Location = new Point(274, 24);
            btnPrev.Size = new Size(156, 34);
            btnPrev.UseVisualStyleBackColor = true;
            btnPrev.Click += delegate(object s, EventArgs e) { app.OpenPreview(); };
            grp.Controls.Add(btnPrev);

            Button btnManual = new Button();
            btnManual.Text = "\u041e\u0442\u043c\u0435\u0442\u0438\u0442\u044c, \u0447\u0442\u043e \u043f\u0435\u0447\u0430\u0442\u044c \u0432\u044b\u043f\u043e\u043b\u043d\u044f\u043b\u0430\u0441\u044c \u0432\u0440\u0443\u0447\u043d\u0443\u044e";
            btnManual.Location = new Point(14, 68);
            btnManual.Size = new Size(416, 30);
            btnManual.UseVisualStyleBackColor = true;
            btnManual.Click += delegate(object s, EventArgs e)
            {
                app.settings.LastPrint = DateTime.Now;
                app.settings.LastReminder = DateTime.MinValue;
                app.settings.Save();
                app.UpdateTip();
                RefreshInfo();
            };
            grp.Controls.Add(btnManual);

            lblInfo = new Label();
            lblInfo.Location = new Point(16, 428);
            lblInfo.Size = new Size(446, 34);
            lblInfo.ForeColor = Color.FromArgb(70, 70, 70);
            lblInfo.Font = new Font("Segoe UI", 8.5f);
            Controls.Add(lblInfo);

            btnSave = new Button();
            btnSave.Text = "\u0421\u043e\u0445\u0440\u0430\u043d\u0438\u0442\u044c";
            btnSave.Location = new Point(274, 466);
            btnSave.Size = new Size(94, 30);
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += delegate(object s, EventArgs e) { SaveAndClose(); };
            Controls.Add(btnSave);

            btnClose = new Button();
            btnClose.Text = "\u0417\u0430\u043a\u0440\u044b\u0442\u044c";
            btnClose.Location = new Point(374, 466);
            btnClose.Size = new Size(88, 30);
            btnClose.UseVisualStyleBackColor = true;
            btnClose.Click += delegate(object s, EventArgs e) { Close(); };
            Controls.Add(btnClose);

            Button btnDonate = new Button();
            btnDonate.Text = "\u2764\ufe0f \u041f\u043e\u0434\u0434\u0435\u0440\u0436\u0430\u0442\u044c";
            btnDonate.Location = new Point(16, 466);
            btnDonate.Size = new Size(130, 30);
            btnDonate.UseVisualStyleBackColor = true;
            btnDonate.Click += delegate(object s, EventArgs e)
            {
                try { Process.Start(new ProcessStartInfo(AppInfo.DonateUrl) { UseShellExecute = true }); } catch { }
            };
            Controls.Add(btnDonate);

            UpdateSuggest();
            RefreshInfo();
        }

        void UpdateSuggest()
        {
            string printer = cmbPrinter.SelectedItem != null ? cmbPrinter.SelectedItem.ToString() : "";
            string why;
            int days = PrinterRules.Suggest(printer, out why);
            lblSuggest.Text = "\u0423\u043c\u043d\u044b\u0439 \u0440\u0435\u0436\u0438\u043c: " + printer + " \u2192 \u043f\u0440\u043e\u0433\u043e\u043d \u0440\u0430\u0437 \u0432 " + AppInfo.RuDays(days) + " (" + why + ")";
            numInterval.Enabled = !chkSmart.Checked;
            if (chkSmart.Checked) numInterval.Value = days;
        }

        public void RefreshInfo()
        {
            Settings st = app.settings;
            int iv = app.GetInterval();
            TimeSpan left = st.LastPrint.AddDays(iv) - DateTime.Now;
            string until;
            if (left.TotalDays <= 0) until = "\u2014 \u0442\u0440\u0435\u0431\u0443\u0435\u0442\u0441\u044f \u043f\u0440\u043e\u0433\u043e\u043d.";
            else until = "\u0441\u043b\u0435\u0434\u0443\u044e\u0449\u0438\u0439 \u043f\u0440\u043e\u0433\u043e\u043d \u0447\u0435\u0440\u0435\u0437 " + AppInfo.RuDays((int)Math.Ceiling(left.TotalDays)) + ".";
            lblInfo.Text = "\u041f\u043e\u0441\u043b\u0435\u0434\u043d\u044f\u044f \u043f\u0435\u0447\u0430\u0442\u044c: " + st.LastPrint.ToString("dd.MM.yyyy HH:mm") + " \u00b7 " + until;
        }

        void SaveAndClose()
        {
            Settings st = app.settings;
            st.Printer = cmbPrinter.SelectedItem != null ? cmbPrinter.SelectedItem.ToString() : "";
            st.Smart = chkSmart.Checked;
            st.IntervalDays = (int)numInterval.Value;
            st.PaperA4 = cmbPaper.SelectedIndex == 1;
            st.PrintQuality = Math.Max(0, Math.Min(2, cmbQuality.SelectedIndex));
            string[] langCodes = new string[] { "ru", "en", "de", "es", "fr", "zh" };
            if (cmbLanguage.SelectedIndex >= 0 && cmbLanguage.SelectedIndex < langCodes.Length)
            {
                st.Language = langCodes[cmbLanguage.SelectedIndex];
                I18n.Lang = st.Language;
            }
            st.NotifyMessage = cmbNotify.SelectedIndex == 1;
            st.Autostart = chkAutostart.Checked;
            st.Save();
            Settings.SetAutostart(st.Autostart);
            app.UpdateTip();
            Close();
        }
    }

    // ---------- Система автообновлений (GitHub Releases OTA) ----------
    static class Updater
    {
        public static void CheckAndUpdate(string currentVersion, bool interactive)
        {
            try
            {
                // Настраиваем современные TLS протоколы
                System.Net.ServicePointManager.SecurityProtocol =
                    (System.Net.SecurityProtocolType)3072 | // Tls12
                    (System.Net.SecurityProtocolType)768  | // Tls11
                    System.Net.SecurityProtocolType.Tls;

                string apiUrl = string.Format("https://api.github.com/repos/{0}/{1}/releases/latest",
                    AppInfo.RepoOwner, AppInfo.RepoName);

                var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(apiUrl);
                req.UserAgent = "PrinterTestRun-Updater";
                req.Accept = "application/vnd.github.v3+json";
                req.Timeout = 15000;

                string json = null;
                using (var resp = req.GetResponse())
                using (var s = resp.GetResponseStream())
                using (var sr = new StreamReader(s))
                {
                    json = sr.ReadToEnd();
                }

                if (string.IsNullOrEmpty(json)) return;

                // Парсинг tag_name ("v1.0.2" или "1.0.2")
                string tagName = ExtractJsonValue(json, "tag_name");
                if (string.IsNullOrEmpty(tagName)) return;

                string cleanRemoteVer = tagName.TrimStart('v', 'V').Trim();
                Version vRemote, vCurrent;
                if (!Version.TryParse(cleanRemoteVer, out vRemote)) return;
                if (!Version.TryParse(currentVersion, out vCurrent)) return;

                if (vRemote <= vCurrent)
                {
                    if (interactive)
                    {
                        MessageBox.Show("У вас установлена самая актуальная версия (" + currentVersion + ").",
                            AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return;
                }

                // Ищем прямую ссылку на скачивание PrinterTestRun.exe или Setup.exe
                string downloadUrl = ExtractAssetDownloadUrl(json, "PrinterTestRun.exe");
                if (string.IsNullOrEmpty(downloadUrl))
                {
                    downloadUrl = ExtractAssetDownloadUrl(json, ".exe");
                }
                if (string.IsNullOrEmpty(downloadUrl)) return;

                // Скачиваем обновление во временный файл
                string tempFile = Path.Combine(Path.GetTempPath(), "PrinterTestRun_update_" + Guid.NewGuid().ToString("N") + ".exe");
                using (var wc = new System.Net.WebClient())
                {
                    wc.Headers["User-Agent"] = "PrinterTestRun-Updater";
                    wc.DownloadFile(downloadUrl, tempFile);
                }

                if (!File.Exists(tempFile) || new FileInfo(tempFile).Length < 10000)
                {
                    try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
                    return;
                }

                // Запускаем процесс замены
                string currentExe = Application.ExecutablePath;
                string scriptPath = Path.Combine(Path.GetTempPath(), "ptr_update_" + Guid.NewGuid().ToString("N") + ".bat");
                int pid = Process.GetCurrentProcess().Id;

                // Скрипт ожидает завершения текущего процесса, заменяет exe и запускает заново
                string scriptContent = string.Format(
                    "@echo off\r\n" +
                    ":waitloop\r\n" +
                    "tasklist /fi \"PID eq {0}\" | find \"{0}\" >nul\r\n" +
                    "if not errorlevel 1 (\r\n" +
                    "    timeout /t 1 /nobreak >nul\r\n" +
                    "    goto waitloop\r\n" +
                    ")\r\n" +
                    "timeout /t 1 /nobreak >nul\r\n" +
                    "move /y \"{1}\" \"{2}\" >nul\r\n" +
                    "start \"\" \"{2}\"\r\n" +
                    "(goto) 2>nul & del \"%~f0\"\r\n",
                    pid, tempFile, currentExe
                );

                File.WriteAllText(scriptPath, scriptContent, System.Text.Encoding.Default);

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = scriptPath;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);

                Application.Exit();
            }
            catch
            {
                // Фоновая ошибка не должна прерывать работу
            }
        }

        static string ExtractJsonValue(string json, string key)
        {
            string marker = "\"" + key + "\":";
            int idx = json.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx == -1) return null;
            int start = json.IndexOf('"', idx + marker.Length);
            if (start == -1) return null;
            int end = json.IndexOf('"', start + 1);
            if (end == -1) return null;
            return json.Substring(start + 1, end - start - 1);
        }

        static string ExtractAssetDownloadUrl(string json, string assetMatch)
        {
            int idx = 0;
            while ((idx = json.IndexOf("\"browser_download_url\":", idx, StringComparison.OrdinalIgnoreCase)) != -1)
            {
                int start = json.IndexOf('"', idx + 23);
                if (start == -1) break;
                int end = json.IndexOf('"', start + 1);
                if (end == -1) break;
                string url = json.Substring(start + 1, end - start - 1);
                if (url.EndsWith(assetMatch, StringComparison.OrdinalIgnoreCase) ||
                    url.IndexOf(assetMatch, StringComparison.OrdinalIgnoreCase) != -1)
                {
                    return url;
                }
                idx = end;
            }
            return null;
        }
    }
}
