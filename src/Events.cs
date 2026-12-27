using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

/// <summary>Menu actions that belong to the events above.</summary>
sealed partial class Azusa {
    readonly Happenings happenings = new Happenings(null, Path.Combine(dir, "signals.txt"));
    Rift rift;      // League of Legends, when a match runs
    ClipWatch clipWatch;    // copying, cutting and pasting
    bool hook;                  // Claude Code tells her directly when it waits for permission
    string occasion;            // today's special greeting, said once after the hello

    void LoadEvents() {
        hook = ClaudeHook.Start(settings, Path.Combine(dir, "Azusa.exe"));
        agents.Infer = !hook;
        Occasion();
    }

    /// <summary>Is today a special day that was not greeted yet? Asked at the start, when a new day begins, and when the birthday is set.</summary>
    void Occasion() {
        string today = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string found = Occasions.On(DateTime.Today, settings.Text("birthday", ""));
        if (events && found != null && settings.Text("occasion", "") != today + found) { occasion = found; settings.Set("occasion", today + found); }
    }

    void SetHook(bool on) {
        string error = ClaudeHook.Set(on, System.Windows.Forms.Application.ExecutablePath);
        if (error != null)
            System.Windows.Forms.MessageBox.Show(Tongue.T("تعذّر تعديل إعدادات Claude Code، ولم يتغير شيء.") + "\n\n" + error, Tongue.Name, System.Windows.Forms.MessageBoxButtons.OK,
                System.Windows.Forms.MessageBoxIcon.Warning, System.Windows.Forms.MessageBoxDefaultButton.Button1,
                Tongue.Box);
        hook = ClaudeHook.Installed();
        settings.Set("claude", hook ? 2 : 0);
        agents.Infer = !hook;
    }

    /// <summary>A small window to choose the day she says happy birthday.</summary>
    void AskBirthday() {
        using (var form = new System.Windows.Forms.Form {
            Text = Tongue.T("عيد ميلادي"), FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen, TopMost = true, ClientSize = new System.Drawing.Size(300, 110),
            RightToLeft = Tongue.Side, RightToLeftLayout = !Tongue.English, Font = new System.Drawing.Font("Segoe UI", 10f) }) {
            var pick = new System.Windows.Forms.DateTimePicker {
                Format = System.Windows.Forms.DateTimePickerFormat.Custom, CustomFormat = "dd MMMM", ShowUpDown = true,
                Location = new System.Drawing.Point(20, 18), Width = 260 };
            DateTime saved;
            if (DateTime.TryParseExact("2024-" + settings.Text("birthday", ""), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out saved)) pick.Value = saved;
            var save = new System.Windows.Forms.Button { Text = Tongue.T("حفظ"), DialogResult = System.Windows.Forms.DialogResult.OK, Location = new System.Drawing.Point(20, 62), Size = new System.Drawing.Size(120, 32) };
            var clear = new System.Windows.Forms.Button { Text = Tongue.T("مسح"), DialogResult = System.Windows.Forms.DialogResult.Abort, Location = new System.Drawing.Point(160, 62), Size = new System.Drawing.Size(120, 32) };
            form.Controls.Add(pick); form.Controls.Add(save); form.Controls.Add(clear);
            form.AcceptButton = save;
            System.Windows.Forms.DialogResult answer = form.ShowDialog();
            if (answer == System.Windows.Forms.DialogResult.OK) settings.Set("birthday", pick.Value.ToString("MM-dd", CultureInfo.InvariantCulture));
            else if (answer == System.Windows.Forms.DialogResult.Abort) settings.Set("birthday", "");
            else return;
            settings.Save();
        }
    }
}
