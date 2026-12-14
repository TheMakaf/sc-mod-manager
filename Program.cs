// SC Mod Manager: client-side mods for Star Conflict 1.99.0.167303 (win64\game.exe).
// Every mod is a list of byte sites in game.exe (offset, stock bytes, allowed new bytes) plus optional Lua blocks.
// The build is recognised by putting every known site back to its stock bytes in memory and comparing the
// SHA-256 with the stock game.exe, so any combination of mods (also from the old heal-numbers.ps1) is accepted.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ScModManager
{
    static class Txt
    {
        public static bool Ru = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
        public static string T(string ru, string en) { return Ru ? ru : en; }
    }

    // One place in game.exe.
    class Site
    {
        public int Offset;
        public byte[] Stock;
        public Site(int offset, string stockHex) { Offset = offset; Stock = Hex(stockHex); }
        public static byte[] Hex(string h)
        {
            var r = new byte[h.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = Convert.ToByte(h.Substring(i * 2, 2), 16);
            return r;
        }
        public bool Is(byte[] exe, byte[] v)
        {
            for (int i = 0; i < v.Length; i++) if (exe[Offset + i] != v[i]) return false;
            return true;
        }
        public void Put(byte[] exe, byte[] v) { Array.Copy(v, 0, exe, Offset, v.Length); }
    }

    class LuaBlock
    {
        public string File, Anchor, Body;
        public LuaBlock(string file, string anchor, string body) { File = file; Anchor = anchor; Body = body; }
    }

    // ---------- heal numbers (same bytes and Lua blocks as heal-numbers.ps1) ----------
    static class Heal
    {
        public static readonly Site[] Sites = {
            new Site(0x1c1755, "837e14ff4c89a424f00100000f84b2010000488b05025ce100488d0dfb5be10033d2ff50483946140f8596010000"),
            new Site(0x1c18b8, "04"),
            new Site(0xaf6b08, "476f744865616c"),
        };
        public static readonly byte[][] New = {
            Site.Hex("4c89a424f0010000488b050c5ce100488d0d055ce10033d2ff5048394614740e3946040f859b0100009090909090"),
            Site.Hex("10"),
            Site.Hex("4865616c457674"),
        };
        public const string Begin = "-- SC heal numbers mod begin\r\n";
        public const string End = "-- SC heal numbers mod end\r\n";
        public static readonly LuaBlock[] Lua = {
            new LuaBlock(@"data\ui\scripts\public\uipublic.lua",
                "function UI:OnPlayerGotHeal( healVal, healerEntityId, healerPlayerIdx )\r\n\r\n\tif UI.HudWnd then\t\r\n\t\tUI.HudWnd:OnPlayerGotHeal( healVal, healerEntityId, healerPlayerIdx )\r\n\tend\r\n\r\nend\r\n",
@"-- patched game.exe: every heal where the local player is the target OR the healer
function UI:OnPlayerHealEvt( healVal, healerEntityId, targetEntityId )
	if UI.HudWnd and UI.HudWnd.OnPlayerHealEvt then
		UI.HudWnd:OnPlayerHealEvt( healVal, healerEntityId, targetEntityId )
	end
end"),
            new LuaBlock(@"data\ui\scripts\windows\hudwnd.lua",
                "function UI.HudWnd:OnPlayerGotHeal( healVal, healerEntityId, healerPlayerIdx )\r\n\r\n\tUI.HudIncomingStates:OnPlayerGotHeal( healVal, healerEntityId, healerPlayerIdx )\r\n\r\nend\r\n",
@"-- heals received keep going to the incoming states (as in stock); own heals on others go to the ally marks
function UI.HudWnd:OnPlayerHealEvt( healVal, healerEntityId, targetEntityId )
	local myShip = _G.CL_GetLocalPlayerShip()
	local myId = myShip and myShip:GetId() or -1
	if targetEntityId == myId then
		UI.HudIncomingStates:OnPlayerGotHeal( healVal, healerEntityId, -1 )
	elseif UI.HudObjectsMarksWnd.OnPlayerDidHeal then
		UI.HudObjectsMarksWnd:OnPlayerDidHeal( healVal, targetEntityId )
	end
end"),
            new LuaBlock(@"data\ui\scripts\windows\hudobjectsmarkswnd.lua",
                "\tself:AddDamageRecord( mark, damageVal, damageFlags )\r\n\r\nend\r\n",
@"-- green numbers for your own heals; ticks within 0.5 s are summed into one number
UI.HudObjectsMarksWnd.scHealColor = 0xff3cff5a
UI.HudObjectsMarksWnd.scHealSumTime = 0.5
function UI.HudObjectsMarksWnd:OnPlayerDidHeal( healVal, targetEntityId )
	if not self:IsOnScreen() then return end
	if UI.HudWnd:IsWorldLookMode( UI.HudWnd:GetMode() ) then return end
	local mark = self.marks[ targetEntityId ]
	if not mark or mark.bDead or mark.bHideDamageRecords then return end
	local curTime = _G.TimerGetGameTime()
	local acc = mark.scHealAcc
	if acc and curTime - acc.time < self.scHealSumTime and mark.damageRecords and mark.damageRecords[ acc.idx ] == acc.record then
		acc.val = acc.val + healVal
		acc.record.metaText:SetText( ""+"" .. tostring( UI:RoundClampOne( acc.val ) ), true )
		return
	end
	self:AddDamageRecord( mark, healVal, 0 )
	local idx = mark.lastDamageRecordIdx
	local record = mark.damageRecords and mark.damageRecords[ idx ]
	if not record then return end
	record.metaText:SetColor( UI:SetAlpha( self.scHealColor, record.alpha ) )
	record.metaText:SetText( ""+"" .. tostring( UI:RoundClampOne( healVal ) ), true )
	mark.scHealAcc = { time = curTime, val = healVal, idx = idx, record = record }
end"),
        };

        public static bool IsOn(byte[] exe)
        {
            for (int i = 0; i < Sites.Length; i++) if (!Sites[i].Is(exe, New[i])) return false;
            return true;
        }
        public static void Set(byte[] exe, bool on)
        {
            for (int i = 0; i < Sites.Length; i++) Sites[i].Put(exe, on ? New[i] : Sites[i].Stock);
        }
    }

    // ---------- space scanner ring colours ----------
    // Function 0x14046c550 stores the colour of each object group on the stack with `movss [rax+disp8], xmmN`
    // (f3 0f 11 MM dd). At those stores xmm0 = 1.0, xmm1 = 0.5, xmm2 = 0.0, so the ModRM byte MM picks the
    // channel value: 0x40 -> 1.0, 0x48 -> 0.5, 0x50 -> 0.0. The colour of an object is added to the ring base
    // colour (0.15 / 0.25 / 0.15) and the ring glows additively: 0 / 0 / 0 just shows the base glow, so it is not offered.
    static class Scanner
    {
        public static readonly string[] GroupsRu = { "Астероиды", "Враги", "Ящики и лут", "Тайники (редкие)" };
        public static readonly string[] GroupsEn = { "Asteroids", "Enemies", "Crates and loot", "Caches (rare)" };
        // file offsets of the ModRM byte, R G B per group
        public static readonly int[,] Off = {
            { 0x46b9ac, 0x46b9c0, 0x46b9a7 },
            { 0x46b9b1, 0x46b9c5, 0x46b9ca },
            { 0x46b9cf, 0x46b9b6, 0x46b9d4 },
            { 0x46b9d9, 0x46b9de, 0x46b9bb },
        };
        // stock channel values in halves (0 = 0, 1 = 0.5, 2 = 1.0)
        public static readonly int[,] Stock = { { 1, 0, 2 }, { 2, 0, 0 }, { 0, 2, 0 }, { 0, 0, 2 } };
        public static readonly int[,] ModDefault = { { 0, 2, 0 }, { 2, 0, 0 }, { 0, 2, 0 }, { 0, 0, 2 } };
        // ring base colour stores (always kept stock): ModRM byte offsets and stock bytes
        public static readonly int[] BaseOff = { 0x46b988, 0x46b98d, 0x46b99a };
        public static readonly byte[] BaseStock = { 0x48, 0x40, 0x48 };
        static readonly byte[] Modrm = { 0x50, 0x48, 0x40 };   // index = halves
        static readonly byte[] DispLow = { 0x00, 0x08, 0x10 };

        public static IEnumerable<Site> Sites()
        {
            for (int g = 0; g < 4; g++) for (int c = 0; c < 3; c++)
                yield return new Site(Off[g, c], Modrm[Stock[g, c]].ToString("x2"));
            for (int i = 0; i < 3; i++) yield return new Site(BaseOff[i], BaseStock[i].ToString("x2"));
        }
        public static bool ValidAt(byte[] exe, int off)
        {
            // movss [rax+disp8], xmm0..2
            if (exe[off - 3] != 0xf3 || exe[off - 2] != 0x0f || exe[off - 1] != 0x11) return false;
            byte m = exe[off];
            return m == 0x40 || m == 0x48 || m == 0x50;
        }
        public static int Read(byte[] exe, int g, int c)
        {
            byte m = exe[Off[g, c]];
            return m == 0x40 ? 2 : m == 0x48 ? 1 : 0;
        }
        public static void Write(byte[] exe, int[,] v)
        {
            for (int g = 0; g < 4; g++) for (int c = 0; c < 3; c++) exe[Off[g, c]] = Modrm[v[g, c]];
            for (int i = 0; i < 3; i++) exe[BaseOff[i]] = BaseStock[i];
        }
        public static bool IsStock(byte[] exe)
        {
            for (int g = 0; g < 4; g++) for (int c = 0; c < 3; c++) if (Read(exe, g, c) != Stock[g, c]) return false;
            return true;
        }
    }

    // 26 colours: each channel 0 / 0.5 / 1, without 0 / 0 / 0
    class ColourItem
    {
        public int R, G, B;
        public ColourItem(int r, int g, int b) { R = r; G = g; B = b; }
        public int Key { get { return R * 9 + G * 3 + B; } }
        public Color Swatch
        {
            get
            {
                // what the ring shows: base 0.15 / 0.25 / 0.15 plus the colour, clamped
                Func<double, double, int> f = (b, v) => (int)(Math.Min(1.0, b + v / 2.0) * 255);
                return Color.FromArgb(f(0.15, R), f(0.25, G), f(0.15, B));
            }
        }
        static string Ch(int v) { return v == 0 ? "0" : v == 1 ? "0.5" : "1"; }
        public string Name
        {
            get
            {
                string n = null;
                switch (Key)
                {
                    case 26: n = Txt.T("белый", "white"); break;
                    case 13: n = Txt.T("серый", "grey"); break;
                    case 18: n = Txt.T("красный", "red"); break;
                    case 6: n = Txt.T("зелёный", "green"); break;
                    case 2: n = Txt.T("синий", "blue"); break;
                    case 24: n = Txt.T("жёлтый", "yellow"); break;
                    case 8: n = Txt.T("голубой", "cyan"); break;
                    case 20: n = Txt.T("пурпурный", "magenta"); break;
                    case 11: n = Txt.T("фиолетовый", "violet"); break;
                    case 21: n = Txt.T("оранжевый", "orange"); break;
                    case 15: n = Txt.T("салатовый", "lime"); break;
                    case 7: n = Txt.T("бирюзовый", "turquoise"); break;
                    case 5: n = Txt.T("лазурный", "azure"); break;
                    case 19: n = Txt.T("розовый", "pink"); break;
                }
                string rgb = Ch(R) + " / " + Ch(G) + " / " + Ch(B);
                return n == null ? rgb : n + "  (" + rgb + ")";
            }
        }
    }

    class MainForm : Form
    {
        const string StockSha = "3B017338E334EC1F3F4C21F53BA7E34A444D8B5B528299781650BAB54B3FD938";
        static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

        TextBox pathBox;
        Label status;
        CheckBox healBox, scanBox;
        ComboBox[] scanCombo = new ComboBox[4];
        Button applyBtn, stockBtn, defBtn;
        List<ColourItem> colours = new List<ColourItem>();
        string exePath;

        static string LangFile { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"SC-Mod-Manager\lang.txt"); } }

        public MainForm()
        {
            Text = "SC Mod Manager";
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(560, 488);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            try { if (File.Exists(LangFile)) Txt.Ru = File.ReadAllText(LangFile).Trim() == "ru"; } catch { }

            for (int r = 2; r >= 0; r--) for (int g = 2; g >= 0; g--) for (int b = 2; b >= 0; b--) if (r + g + b > 0) colours.Add(new ColourItem(r, g, b));
            BuildUi(FindGame() ?? "");
        }

        // language switch: rebuild the window, keep what the user has chosen but not applied yet
        void SwitchLanguage(bool ru)
        {
            if (ru == Txt.Ru) return;
            string path = pathBox.Text;
            bool heal = healBox.Checked, scan = scanBox.Checked;
            var sel = new object[4];
            for (int g = 0; g < 4; g++) sel[g] = scanCombo[g].SelectedItem;
            Txt.Ru = ru;
            try { Directory.CreateDirectory(Path.GetDirectoryName(LangFile)); File.WriteAllText(LangFile, ru ? "ru" : "en"); } catch { }
            SuspendLayout();
            Controls.Clear();
            BuildUi(path);
            if (exePath != null)
            {
                healBox.Checked = heal; scanBox.Checked = scan;
                for (int g = 0; g < 4; g++) { scanCombo[g].SelectedItem = sel[g]; scanCombo[g].Enabled = scan; }
                defBtn.Enabled = scan;
            }
            ResumeLayout();
        }

        void BuildUi(string path)
        {
            pathBox = new TextBox(); status = new Label(); healBox = new CheckBox(); scanBox = new CheckBox();
            applyBtn = new Button(); stockBtn = new Button(); defBtn = new Button();

            var gl = new Label { Text = Txt.T("Папка игры:", "Game folder:"), Location = new Point(12, 15), AutoSize = true };
            pathBox.SetBounds(100, 12, 282, 23);
            var browse = new Button { Text = Txt.T("Обзор…", "Browse…") };
            browse.SetBounds(388, 11, 80, 25);
            var lang = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            lang.SetBounds(476, 12, 72, 23);
            lang.Items.AddRange(new object[] { "Русский", "English" });
            lang.SelectedIndex = Txt.Ru ? 0 : 1;
            lang.SelectedIndexChanged += delegate { bool ru = lang.SelectedIndex == 0; BeginInvoke((Action)(() => SwitchLanguage(ru))); };
            browse.Click += delegate
            {
                using (var d = new FolderBrowserDialog())
                {
                    d.Description = Txt.T("Папка Star Conflict (в ней есть win64 и data)", "Star Conflict folder (contains win64 and data)");
                    if (d.ShowDialog(this) == DialogResult.OK) { pathBox.Text = d.SelectedPath; Reload(); }
                }
            };
            status.SetBounds(12, 42, 536, 36);

            var healGroup = new GroupBox { Text = Txt.T("Цифры отхила", "Heal numbers") };
            healGroup.SetBounds(12, 82, 536, 70);
            healBox.Text = Txt.T("Зелёные числа над союзниками, которых лечишь ты", "Green numbers over allies you heal");
            healBox.SetBounds(12, 22, 510, 22);
            var healNote = new Label { Text = Txt.T("Меняет 3 места в game.exe и 3 UI-файла Lua.", "Changes 3 places in game.exe and 3 UI Lua files."), ForeColor = SystemColors.GrayText };
            healNote.SetBounds(30, 45, 490, 18);
            healGroup.Controls.Add(healBox); healGroup.Controls.Add(healNote);

            var scanGroup = new GroupBox { Text = Txt.T("Кольцо пространственного сканера (клавиша X)", "Space scanner ring (key X)") };
            scanGroup.SetBounds(12, 158, 536, 268);
            scanBox.Text = Txt.T("Свои цвета отметок на кольце", "Custom mark colours on the ring");
            scanBox.SetBounds(12, 22, 300, 22);
            scanBox.CheckedChanged += delegate
            {
                foreach (var c in scanCombo) c.Enabled = scanBox.Checked;
                defBtn.Enabled = scanBox.Checked;
                // ticked by the user while the lists show stock: offer the mod default
                if (scanBox.Checked && !loading && CombosAreStock()) SetCombos(Scanner.ModDefault);
            };
            scanGroup.Controls.Add(scanBox);
            for (int g = 0; g < 4; g++)
            {
                var l = new Label { Text = Txt.Ru ? Scanner.GroupsRu[g] : Scanner.GroupsEn[g], AutoSize = true, Location = new Point(14, 58 + g * 34) };
                var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 20, MaxDropDownItems = 14 };
                cb.SetBounds(160, 54 + g * 34, 360, 26);
                foreach (var c in colours) cb.Items.Add(c);
                int gi = g;
                cb.DrawItem += (s, e) => DrawColour(e, gi);
                scanCombo[g] = cb;
                scanGroup.Controls.Add(l); scanGroup.Controls.Add(cb);
            }
            defBtn.Text = Txt.T("Цвета мода по умолчанию", "Mod default colours");
            defBtn.SetBounds(160, 192, 200, 27);
            defBtn.Click += delegate { SetCombos(Scanner.ModDefault); };
            var scanNote = new Label { Text = Txt.T("Цвет складывается со свечением кольца, поэтому чёрного нет и убрать отметку нельзя.", "The colour adds to the ring glow, so there is no black and a mark cannot be hidden."), ForeColor = SystemColors.GrayText };
            scanNote.SetBounds(12, 224, 516, 36);
            scanGroup.Controls.Add(defBtn); scanGroup.Controls.Add(scanNote);

            applyBtn.Text = Txt.T("Применить", "Apply");
            applyBtn.SetBounds(332, 438, 104, 32);
            applyBtn.Click += delegate { Apply(false); };
            stockBtn.Text = Txt.T("Всё в сток", "All stock");
            stockBtn.SetBounds(444, 438, 104, 32);
            stockBtn.Click += delegate { Apply(true); };
            var site = new LinkLabel { Text = "Star Conflict Europe (Unofficial Server)", AutoSize = true, Location = new Point(12, 447) };
            site.LinkClicked += delegate { Process.Start("https://star-conflict-eu-server.mak17.workers.dev"); };

            Controls.AddRange(new Control[] { gl, pathBox, browse, lang, status, healGroup, scanGroup, applyBtn, stockBtn, site });
            pathBox.Leave += delegate { Reload(); };

            pathBox.Text = path;
            Reload();
        }

        void DrawColour(DrawItemEventArgs e, int group)
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            var c = (ColourItem)((ComboBox)scanCombo[group]).Items[e.Index];
            var r = new Rectangle(e.Bounds.X + 3, e.Bounds.Y + 3, 34, e.Bounds.Height - 6);
            using (var b = new SolidBrush(c.Swatch)) e.Graphics.FillRectangle(b, r);
            e.Graphics.DrawRectangle(Pens.Black, r);
            string t = c.Name;
            if (c.R == Scanner.Stock[group, 0] && c.G == Scanner.Stock[group, 1] && c.B == Scanner.Stock[group, 2]) t += Txt.T("  — сток", "  — stock");
            TextRenderer.DrawText(e.Graphics, t, e.Font, new Point(e.Bounds.X + 44, e.Bounds.Y + 2), e.ForeColor);
            e.DrawFocusRectangle();
        }

        bool loading;

        bool CombosAreStock()
        {
            for (int g = 0; g < 4; g++)
            {
                var c = scanCombo[g].SelectedItem as ColourItem;
                if (c == null || c.R != Scanner.Stock[g, 0] || c.G != Scanner.Stock[g, 1] || c.B != Scanner.Stock[g, 2]) return false;
            }
            return true;
        }

        void SetCombos(int[,] v)
        {
            for (int g = 0; g < 4; g++)
            {
                scanCombo[g].SelectedItem = null;
                // a colour not in the list (0 / 0 / 0 from an older version) falls back to the mod default
                for (int pass = 0; pass < 2 && scanCombo[g].SelectedItem == null; pass++)
                {
                    int[,] w = pass == 0 ? v : Scanner.ModDefault;
                    foreach (ColourItem c in scanCombo[g].Items)
                        if (c.R == w[g, 0] && c.G == w[g, 1] && c.B == w[g, 2]) { scanCombo[g].SelectedItem = c; break; }
                }
            }
        }

        static string Sha(byte[] b)
        {
            using (var s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(b)).Replace("-", "");
        }

        static IEnumerable<Site> AllSites()
        {
            foreach (var s in Heal.Sites) yield return s;
            foreach (var s in Scanner.Sites()) yield return s;
        }

        // null = OK, else the reason
        string Check(byte[] exe)
        {
            if (exe.Length < 0xb00000) return Txt.T("это не game.exe", "this is not game.exe");
            for (int g = 0; g < 4; g++) for (int c = 0; c < 3; c++)
                if (!Scanner.ValidAt(exe, Scanner.Off[g, c])) return Txt.T("неизвестная версия game.exe", "unknown game.exe version");
            var copy = (byte[])exe.Clone();
            foreach (var s in AllSites()) s.Put(copy, s.Stock);
            if (Sha(copy) != StockSha) return Txt.T("неизвестная версия game.exe (нужна 1.99.0.167303). Проверь целостность файлов в Steam.", "unknown game.exe version (needs 1.99.0.167303). Verify the game files in Steam.");
            return null;
        }

        void Reload()
        {
            exePath = null;
            bool ok = false;
            string g = pathBox.Text.Trim();
            string exe = g.Length > 0 ? Path.Combine(g, @"win64\game.exe") : "";
            if (exe.Length == 0 || !File.Exists(exe))
                SetStatus(Txt.T("game.exe не найден. Укажи папку игры (в ней есть win64 и data).", "game.exe not found. Choose the game folder (it contains win64 and data)."), false);
            else
            {
                byte[] b = File.ReadAllBytes(exe);
                string err = Check(b);
                if (err != null) SetStatus(err, false);
                else
                {
                    ok = true;
                    exePath = exe;
                    healBox.Checked = Heal.IsOn(b) && HealLuaPresent(g);
                    bool custom = !Scanner.IsStock(b);
                    loading = true;
                    scanBox.Checked = custom;
                    loading = false;
                    var v = new int[4, 3];
                    for (int i = 0; i < 4; i++) for (int c = 0; c < 3; c++) v[i, c] = Scanner.Read(b, i, c);
                    SetCombos(v);
                    SetStatus(Txt.T("game.exe 1.99.0.167303: подходит.", "game.exe 1.99.0.167303: supported."), true);
                }
            }
            healBox.Enabled = scanBox.Enabled = applyBtn.Enabled = stockBtn.Enabled = ok;
            foreach (var c in scanCombo) c.Enabled = ok && scanBox.Checked;
            defBtn.Enabled = ok && scanBox.Checked;
        }

        void SetStatus(string s, bool good) { status.Text = s; status.ForeColor = good ? Color.DarkGreen : Color.DarkRed; }

        bool HealLuaPresent(string game)
        {
            foreach (var l in Heal.Lua)
            {
                string f = Path.Combine(game, l.File);
                if (!File.Exists(f) || Latin1.GetString(File.ReadAllBytes(f)).IndexOf(Heal.Begin, StringComparison.Ordinal) < 0) return false;
            }
            return true;
        }

        // Puts the block after its anchor (on) or removes it (off). Returns the new text, or throws.
        static string LuaText(string text, LuaBlock l, bool on)
        {
            string pattern = "\r\n" + Regex.Escape(Heal.Begin) + "(?s).*?" + Regex.Escape(Heal.End);
            string clean = Regex.Replace(text, pattern, "");
            if (!on) return clean;
            int i = clean.IndexOf(l.Anchor, StringComparison.Ordinal);
            if (i < 0 || clean.IndexOf(l.Anchor, i + 1, StringComparison.Ordinal) >= 0)
                throw new Exception(Txt.T("Неизвестная версия ", "Unknown version of ") + l.File);
            int at = i + l.Anchor.Length;
            string body = Regex.Replace(l.Body.Trim(), "\r?\n", "\r\n") + "\r\n";
            return clean.Substring(0, at) + "\r\n" + Heal.Begin + body + Heal.End + clean.Substring(at);
        }

        void Apply(bool allStock)
        {
            try
            {
                if (exePath == null) return;
                foreach (var p in Process.GetProcessesByName("game"))
                {
                    string pp = null;
                    try { pp = p.MainModule.FileName; } catch { }
                    if (pp == null || string.Equals(Path.GetFullPath(pp), Path.GetFullPath(exePath), StringComparison.OrdinalIgnoreCase))
                    { MessageBox.Show(this, Txt.T("Сначала закрой игру.", "Close the game first."), Text); return; }
                }
                string game = Path.GetDirectoryName(Path.GetDirectoryName(exePath));
                byte[] b = File.ReadAllBytes(exePath);
                string err = Check(b);
                if (err != null) { SetStatus(err, false); return; }
                bool heal = !allStock && healBox.Checked;
                bool scan = !allStock && scanBox.Checked;

                // Lua first (all in memory), so an unknown UI file stops everything before any write
                var luaNew = new Dictionary<string, string>();
                foreach (var l in Heal.Lua)
                {
                    string f = Path.Combine(game, l.File);
                    if (!File.Exists(f)) { if (heal) throw new Exception(Txt.T("Нет файла ", "File not found: ") + l.File); continue; }
                    string t = Latin1.GetString(File.ReadAllBytes(f));
                    string n = LuaText(t, l, heal);
                    if (n != t) luaNew[f] = n;
                }

                var nb = (byte[])b.Clone();
                Heal.Set(nb, heal);
                var v = new int[4, 3];
                for (int g = 0; g < 4; g++)
                {
                    var c = scan ? (ColourItem)scanCombo[g].SelectedItem : null;
                    v[g, 0] = c != null ? c.R : Scanner.Stock[g, 0];
                    v[g, 1] = c != null ? c.G : Scanner.Stock[g, 1];
                    v[g, 2] = c != null ? c.B : Scanner.Stock[g, 2];
                }
                Scanner.Write(nb, v);
                if (Check(nb) != null) throw new Exception("internal check failed, nothing changed");

                bool exeChanged = Sha(nb) != Sha(b);
                if (exeChanged)
                {
                    string bak = exePath + ".scmm-backup";
                    if (!File.Exists(bak)) File.Copy(exePath, bak);
                    string tmp = exePath + ".scmm-new";
                    File.WriteAllBytes(tmp, nb);
                    File.Copy(tmp, exePath, true);
                    File.Delete(tmp);
                }
                foreach (var kv in luaNew) File.WriteAllBytes(kv.Key, Latin1.GetBytes(kv.Value));
                Reload();
                SetStatus(exeChanged || luaNew.Count > 0
                    ? Txt.T("Готово. Запускай игру как обычно.", "Done. Start the game as usual.")
                    : Txt.T("Ничего не изменилось: всё уже так.", "Nothing to change: already set."), true);
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message, false);
            }
        }

        static string FindGame()
        {
            var roots = new List<string>();
            foreach (var k in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam" })
                foreach (var n in new[] { "SteamPath", "InstallPath" })
                {
                    try { var v = Registry.GetValue(k, n, null) as string; if (!string.IsNullOrEmpty(v)) roots.Add(v.Replace('/', '\\')); } catch { }
                }
            var libs = new List<string>();
            foreach (var r in roots)
            {
                libs.Add(r);
                string vdf = Path.Combine(r, @"steamapps\libraryfolders.vdf");
                try
                {
                    if (File.Exists(vdf))
                        foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                            libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                }
                catch { }
            }
            foreach (var l in libs)
            {
                string g = Path.Combine(l, @"steamapps\common\star conflict");
                if (File.Exists(Path.Combine(g, @"win64\game.exe"))) return g;
            }
            return null;
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
