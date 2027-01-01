using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PrinterTestRunSetup
{
    static class Setup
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

        public const string AppName = "Printer test run 1.0";

        public static string DefaultAppDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs\\PrinterTestRun");
            }
        }

        public static string DataDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PrinterTestRun");
            }
        }

        public static string AppExeFor(string dir)
        {
            return Path.Combine(dir, "PrinterTestRun.exe");
        }

        public static string UninstallExeFor(string dir)
        {
            return Path.Combine(dir, "Uninstall Printer test run.exe");
        }

        public static string StartMenuDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Microsoft\\Windows\\Start Menu\\Programs\\Printer test run");
            }
        }

        // Папка предыдущей установки (из реестра) либо папка по умолчанию
        public static string InstalledDir()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PrinterTestRun"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("InstallLocation");
                        if (v != null && Directory.Exists(v.ToString())) return v.ToString();
                    }
                }
            }
            catch { }
            return DefaultAppDir;
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool uninstall = false;
            bool silent = false;
            if (args != null)
                foreach (string a in args)
                {
                    if (a == null) continue;
                    string l = a.ToLowerInvariant();
                    if (l == "/uninstall") uninstall = true;
                    if (l == "/silent") silent = true;
                }

            if (uninstall)
            {
                // Если установщик запущен из папки программы — копируем себя во временную
                // папку, чтобы после выхода можно было удалить файлы
                string self = Assembly.GetExecutingAssembly().Location;
                bool selfInTemp = self.StartsWith(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase);
                if (!selfInTemp)
                {
                    try
                    {
                        string tmp = Path.Combine(Path.GetTempPath(), "ptrun-setup-" + Guid.NewGuid().ToString("N") + ".exe");
                        File.Copy(self, tmp, true);
                        Process.Start(new ProcessStartInfo(tmp, "/uninstall /fromtemp") { UseShellExecute = true });
                        return;
                    }
                    catch { }
                }

                if (!silent)
                {
                    DialogResult r = MessageBox.Show(
                        "\u0423\u0434\u0430\u043b\u0438\u0442\u044c " + AppName + " \u0438 \u0432\u0441\u0435 \u0435\u0433\u0444\u0430\u0439\u043b\u044b?",
                        AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) return;
                }

                UninstallCore();
                if (!silent)
                    MessageBox.Show("\u041f\u0440\u043e\u0433\u0440\u0430\u043c\u043c\u0430 \u0443\u0434\u0430\u043b\u0435\u043d\u0430.", AppName,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (silent)
            {
                Install(delegate(string m, int p) { }, DefaultAppDir);
            }
            else Application.Run(new InstallForm());
        }

        public static void KillApp()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("PrinterTestRun"))
                {
                    try { p.Kill(); p.WaitForExit(3000); } catch { }
                }
            }
            catch { }
        }

        public static void Install(Action<string, int> progress, string dir)
        {
            if (dir == null || dir.Trim().Length == 0) dir = DefaultAppDir;
            dir = dir.Trim();
            KillApp();

            progress("\u041a\u043e\u043f\u0438\u0440\u043e\u0432\u0430\u043d\u0438\u0435 \u0444\u0430\u0439\u043b\u043e\u0432\u2026", 20);
            Directory.CreateDirectory(dir);
            string exe = AppExeFor(dir);
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.bin");
            if (s != null)
            {
                using (s)
                using (FileStream f = new FileStream(exe, FileMode.Create, FileAccess.Write))
                {
                    byte[] buf = new byte[8192];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) f.Write(buf, 0, n);
                }
            }
            else
            {
                // Если запущен рядом с PrinterTestRun.exe, берем локальный файл
                string localExe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PrinterTestRun.exe");
                if (File.Exists(localExe))
                {
                    File.Copy(localExe, exe, true);
                }
                else
                {
                    throw new InvalidOperationException("Не найден исполняемый файл PrinterTestRun.exe для установки.");
                }
            }

            // установщик для удаления через «Приложения и возможности»
            string self = Assembly.GetExecutingAssembly().Location;
            string uninstaller = UninstallExeFor(dir);
            try
            {
                if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstaller), StringComparison.OrdinalIgnoreCase))
                    File.Copy(self, uninstaller, true);
            }
            catch { }
            Thread.Sleep(250);

            progress("\u0421\u043e\u0437\u0434\u0430\u043d\u0438\u0435 \u044f\u0440\u043b\u044b\u043a\u043e\u0432 \u0432 \u043c\u0435\u043d\u044e \u00ab\u041f\u0443\u0441\u043a\u00bb\u2026", 55);
            Directory.CreateDirectory(StartMenuDir);
            CreateShortcut(Path.Combine(StartMenuDir, AppName + ".lnk"), exe, dir);
            Thread.Sleep(250);

            progress("\u0420\u0435\u0433\u0438\u0441\u0442\u0440\u0430\u0446\u0438\u044f \u0432 \u0441\u0438\u0441\u0442\u0435\u043c\u0435\u2026", 85);

            // автозагрузка
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                if (k != null) k.SetValue("PrinterTestRun", "\"" + exe + "\"");

            // запись для раздела «Приложения и возможности» Windows
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PrinterTestRun"))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayIcon", exe);
                k.SetValue("Publisher", AppName);
                k.SetValue("InstallLocation", dir);
                k.SetValue("UninstallString", "\"" + uninstaller + "\" /uninstall");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                try { k.SetValue("EstimatedSize", (int)(new FileInfo(exe).Length / 1024), RegistryValueKind.DWord); } catch { }
            }
            Thread.Sleep(250);

            // определение языка системы
            string lang = "en";
            string culture = System.Globalization.CultureInfo.CurrentUICulture.Name;
            if (culture.StartsWith("ru", StringComparison.OrdinalIgnoreCase)) lang = "ru";
            else if (culture.StartsWith("uk", StringComparison.OrdinalIgnoreCase)) lang = "uk";
            else if (culture.StartsWith("de", StringComparison.OrdinalIgnoreCase)) lang = "de";
            else if (culture.StartsWith("fr", StringComparison.OrdinalIgnoreCase)) lang = "fr";
            else if (culture.StartsWith("es", StringComparison.OrdinalIgnoreCase)) lang = "es";
            
            // запись в settings.txt (в DataDir)
            try
            {
                Directory.CreateDirectory(DataDir);
                File.WriteAllText(Path.Combine(DataDir, "settings.txt"), "lang=" + lang);
            }
            catch { }

            progress("\u0413\u043e\u0442\u043e\u0432\u043e \u043a \u0438\u0441\u043f\u043e\u043b\u044c\u0437\u043e\u0432\u0430\u043d\u0438\u044e!", 100);
        }

        public static void UninstallCore()
        {
            KillApp();

            string dir = InstalledDir();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    if (k != null) k.DeleteValue("PrinterTestRun", false);
            }
            catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PrinterTestRun", false); }
            catch { }
            try { if (Directory.Exists(StartMenuDir)) Directory.Delete(StartMenuDir, true); }
            catch { }

            TryDeleteDir(dir);
            if (!string.Equals(dir, DefaultAppDir, StringComparison.OrdinalIgnoreCase))
                TryDeleteDir(DefaultAppDir);   // установка в папку по умолчанию (если была раньше)
            try { if (Directory.Exists(DataDir)) Directory.Delete(DataDir, true); } catch { }
        }

        static void TryDeleteDir(string dir)
        {
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
            catch
            {
                Thread.Sleep(500);
                try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
            }
        }

        public static void CreateShortcut(string lnkPath, string target, string workDir)
        {
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            object sc = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            sc.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            sc.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
            sc.GetType().InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { AppName + " \u2014 \u043d\u0430\u043f\u043e\u043c\u0438\u043d\u0430\u043d\u0438\u0435 \u043e \u043f\u0440\u043e\u0433\u043e\u043d\u0435 \u043f\u0435\u0447\u0430\u0442\u0430\u044e\u0449\u0435\u0439 \u0433\u043e\u043b\u043e\u0432\u043a\u0438" });
            sc.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            sc.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }
    }

    class InstallForm : Form
    {
        Panel header;
        Label lblStatus;
        ProgressBar bar;
        TextBox txtDir;
        CheckBox chkLaunch;
        Button btn;
        bool done;

        public InstallForm()
        {
            Text = "\u0423\u0441\u0442\u0430\u043d\u043e\u0432\u043a\u0430 \u2014 " + Setup.AppName;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(470, 316);
            try { Icon = Setup.GetAppIcon(); } catch { }

            header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 84;
            header.BackColor = Color.FromArgb(30, 40, 64);
            Controls.Add(header);

            try
            {
                Icon ico = Setup.GetAppIcon();
                PictureBox pb = new PictureBox();
                pb.Image = ico.ToBitmap();
                pb.SizeMode = PictureBoxSizeMode.StretchImage;
                pb.Size = new Size(48, 48);
                pb.Location = new Point(22, 18);
                header.Controls.Add(pb);
            }
            catch { }

            Label lblTitle = new Label();
            lblTitle.Text = Setup.AppName;
            lblTitle.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(86, 16);
            lblTitle.AutoSize = true;
            header.Controls.Add(lblTitle);

            Label sub = new Label();
            sub.Text = "\u041d\u0430\u043f\u043e\u043c\u0438\u043d\u0430\u043d\u0438\u0435 \u043e \u043f\u0440\u043e\u0433\u043e\u043d\u0435 \u043f\u0435\u0447\u0430\u0442\u0430\u044e\u0449\u0435\u0439 \u0433\u043e\u043b\u043e\u0432\u043a\u0438";
            sub.Font = new Font("Segoe UI", 9f);
            sub.ForeColor = Color.FromArgb(150, 165, 195);
            sub.Location = new Point(88, 50);
            sub.AutoSize = true;
            header.Controls.Add(sub);

            lblStatus = new Label();
            lblStatus.Location = new Point(22, 104);
            lblStatus.Size = new Size(426, 22);
            lblStatus.Text = "\u0413\u043e\u0442\u043e\u0432\u044b \u043a \u0443\u0441\u0442\u0430\u043d\u043e\u0432\u043a\u0435. \u0412\u044b\u0431\u0435\u0440\u0438\u0442\u0435 \u043f\u0430\u043f\u043a\u0443 \u0438 \u043d\u0430\u0436\u043c\u0438\u0442\u0435 \u00ab\u0423\u0441\u0442\u0430\u043d\u043e\u0432\u0438\u0442\u044c\u00bb.";
            Controls.Add(lblStatus);

            bar = new ProgressBar();
            bar.Location = new Point(22, 132);
            bar.Size = new Size(426, 20);
            bar.Style = ProgressBarStyle.Continuous;
            Controls.Add(bar);

            Label lblDir = new Label();
            lblDir.Text = "\u041f\u0430\u043f\u043a\u0430 \u0443\u0441\u0442\u0430\u043d\u043e\u0432\u043a\u0438:";
            lblDir.Location = new Point(22, 166);
            lblDir.AutoSize = true;
            Controls.Add(lblDir);

            txtDir = new TextBox();
            txtDir.Location = new Point(22, 190);
            txtDir.Size = new Size(316, 24);
            txtDir.Text = Setup.DefaultAppDir;
            Controls.Add(txtDir);

            Button btnBrowse = new Button();
            btnBrowse.Text = "\u041e\u0431\u0437\u043e\u0440\u2026";
            btnBrowse.Location = new Point(346, 189);
            btnBrowse.Size = new Size(102, 26);
            btnBrowse.UseVisualStyleBackColor = true;
            btnBrowse.Click += delegate(object s, EventArgs e)
            {
                using (FolderBrowserDialog d = new FolderBrowserDialog())
                {
                    d.Description = "\u0412\u044b\u0431\u0435\u0440\u0438\u0442\u0435 \u043f\u0430\u043f\u043a\u0443 \u0434\u043b\u044f \u0443\u0441\u0442\u0430\u043d\u043e\u0432\u043a\u0438 " + Setup.AppName;
                    d.SelectedPath = txtDir.Text;
                    if (d.ShowDialog(this) == DialogResult.OK) txtDir.Text = d.SelectedPath;
                }
            };
            Controls.Add(btnBrowse);

            chkLaunch = new CheckBox();
            chkLaunch.Text = "\u0417\u0430\u043f\u0443\u0441\u0442\u0438\u0442\u044c " + Setup.AppName + " \u0441\u0435\u0439\u0447\u0430\u0441";
            chkLaunch.Location = new Point(22, 226);
            chkLaunch.AutoSize = true;
            chkLaunch.Checked = true;
            chkLaunch.Visible = false;
            Controls.Add(chkLaunch);

            btn = new Button();
            btn.Text = "\u0423\u0441\u0442\u0430\u043d\u043e\u0432\u0438\u0442\u044c";
            btn.Location = new Point(288, 262);
            btn.Size = new Size(160, 40);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Color.FromArgb(0, 122, 204);
            btn.ForeColor = Color.White;
            btn.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            btn.Click += OnButtonClick;
            Controls.Add(btn);

            AcceptButton = btn;
        }

        void OnButtonClick(object sender, EventArgs e)
        {
            if (!done)
            {
                string dir = txtDir.Text.Trim();
                if (dir.Length == 0)
                {
                    MessageBox.Show("\u0423\u043a\u0430\u0436\u0438\u0442\u0435 \u043f\u0430\u043f\u043a\u0443 \u0434\u043b\u044f \u0443\u0441\u0442\u0430\u043d\u043e\u0432\u043a\u0438.", Setup.AppName,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                btn.Enabled = false;
                txtDir.Enabled = false;
                try
                {
                    Setup.Install(delegate(string msg, int pct)
                    {
                        lblStatus.Text = msg;
                        bar.Value = pct;
                        Application.DoEvents();
                    }, dir);
                    done = true;
                    lblStatus.Text = "\u0423\u0441\u0442\u0430\u043d\u043e\u0432\u043b\u0435\u043d\u043e \u0432 \u043f\u0430\u043f\u043a\u0443 " + dir + ".";
                    chkLaunch.Visible = true;
                    btn.Text = "\u0413\u043e\u0442\u043e\u0432\u043e";
                    btn.Enabled = true;
                    AcceptButton = null;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("\u041e\u0448\u0438\u0431\u043a\u0430 \u0443\u0441\u0442\u0430\u043d\u043e\u0432\u043a\u0438:\n" + ex.Message,
                        Setup.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    btn.Enabled = true;
                    txtDir.Enabled = true;
                }
            }
            else
            {
                if (chkLaunch.Checked)
                {
                    try { Process.Start(new ProcessStartInfo(Setup.AppExeFor(txtDir.Text.Trim()) ) { UseShellExecute = true }); } catch { }
                }
                Close();
            }
        }
    }
}
