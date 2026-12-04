using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoClicker
{
    public class Form1 : Form
    {
        [DllImport("user32.dll")]
        static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, int dwExtraInfo);

        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const uint MOUSEEVENTF_LEFTDOWN = 0x02;
        private const uint MOUSEEVENTF_LEFTUP = 0x04;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x08;
        private const uint MOUSEEVENTF_RIGHTUP = 0x10;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x20;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x40;

        private const int HOTKEY_ID = 1;
        private uint currentHotkey = 0x75; // F6 по умолчанию

        private System.Windows.Forms.Timer clickTimer;
        private NumericUpDown intervalInput;
        private NumericUpDown randomOffsetInput;
        private NumericUpDown maxClicksInput;
        private ComboBox mouseButtonSelect;
        private ComboBox hotkeySelect;
        private CheckBox topMostCheck;
        private CheckBox fixedPosCheck;
        private Button pickPosButton;
        private Button toggleButton;
        private Label statusLabel;
        private Label counterLabel;

        private bool isRunning = false;
        private bool isPickingPos = false;
        private int clickCount = 0;
        private Point savedPoint = new Point(0, 0);
        private Random rng = new Random();

        private readonly Color bgDark = Color.FromArgb(24, 24, 28);
        private readonly Color panelDark = Color.FromArgb(34, 34, 40);
        private readonly Color textLight = Color.FromArgb(240, 240, 245);
        private readonly Color textMuted = Color.FromArgb(160, 160, 175);
        private readonly Color accentGreen = Color.FromArgb(46, 204, 113);
        private readonly Color accentRed = Color.FromArgb(231, 76, 60);
        private readonly Color accentBlue = Color.FromArgb(52, 152, 219);

        public Form1()
        {
            this.Text = "AutoClicker Pro v2.0";
            this.Size = new Size(370, 420);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = bgDark;
            this.ForeColor = textLight;
            this.Font = new Font("Segoe UI", 9.5f);
            this.Icon = CreateAppIcon();

            Label titleLbl = new Label()
            {
                Text = "⚡ AUTOCLICKER PRO",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = accentGreen,
                Location = new Point(20, 15),
                AutoSize = true
            };

            // 1. Интервал
            AddLabel("Интервал (мс):", 20, 58);
            intervalInput = CreateDarkNumeric(190, 55, 10, 60000, 100);

            // 2. Разброс
            AddLabel("Разброс ± (мс):", 20, 93);
            randomOffsetInput = CreateDarkNumeric(190, 90, 0, 5000, 15);

            // 3. Лимит кликов
            AddLabel("Лимит кликов (0 = ∞):", 20, 128);
            maxClicksInput = CreateDarkNumeric(190, 125, 0, 1000000, 0);

            // 4. Кнопка мыши
            AddLabel("Кнопка мыши:", 20, 163);
            mouseButtonSelect = CreateDarkCombo(190, 160);
            mouseButtonSelect.Items.AddRange(new object[] { "Левая (ЛКМ)", "Правая (ПКМ)", "Средняя (СКМ)" });
            mouseButtonSelect.SelectedIndex = 0;

            // 5. Горячая клавиша
            AddLabel("Горячая клавиша:", 20, 198);
            hotkeySelect = CreateDarkCombo(190, 195);
            for (int i = 1; i <= 12; i++) hotkeySelect.Items.Add($"F{i}");
            hotkeySelect.SelectedIndex = 5; // F6
            hotkeySelect.SelectedIndexChanged += (s, e) => UpdateHotkey();

            // 6. Фиксация координат
            fixedPosCheck = new CheckBox()
            {
                Text = "Кликать в точку (X: 0, Y: 0)",
                Location = new Point(20, 235),
                ForeColor = textLight,
                AutoSize = true
            };

            pickPosButton = new Button()
            {
                Text = "Выбрать",
                Location = new Point(250, 232),
                Size = new Size(80, 25),
                BackColor = accentBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            pickPosButton.FlatAppearance.BorderSize = 0;
            pickPosButton.Click += StartPickingPosition;

            // 7. Поверх всех окон
            topMostCheck = new CheckBox()
            {
                Text = "Поверх всех окон",
                Location = new Point(20, 267),
                ForeColor = textLight,
                AutoSize = true
            };
            topMostCheck.CheckedChanged += (s, e) => this.TopMost = topMostCheck.Checked;

            // Кнопка Старт / Стоп
            toggleButton = new Button()
            {
                Text = "СТАРТ  [ F6 ]",
                Location = new Point(20, 302),
                Size = new Size(310, 44),
                BackColor = accentGreen,
                ForeColor = Color.FromArgb(15, 15, 20),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            toggleButton.FlatAppearance.BorderSize = 0;
            toggleButton.Click += (s, e) => ToggleClicker();

            // Статус и счётчик
            statusLabel = new Label()
            {
                Text = "● Остановлен",
                Location = new Point(20, 356),
                AutoSize = true,
                ForeColor = accentRed,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };

            counterLabel = new Label()
            {
                Text = "Кликов: 0",
                Location = new Point(230, 356),
                AutoSize = true,
                ForeColor = textMuted
            };

            this.Controls.AddRange(new Control[] {
                titleLbl, intervalInput, randomOffsetInput, maxClicksInput,
                mouseButtonSelect, hotkeySelect, fixedPosCheck, pickPosButton,
                topMostCheck, toggleButton, statusLabel, counterLabel
            });

            clickTimer = new System.Windows.Forms.Timer();
            clickTimer.Tick += OnTimerTick;

            RegisterHotKey(this.Handle, HOTKEY_ID, 0, currentHotkey);
        }

        private Icon CreateAppIcon()
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(bgDark);
                using (Brush b = new SolidBrush(accentGreen))
                {
                    Point[] bolt = { new Point(18, 2), new Point(7, 17), new Point(15, 17), new Point(13, 30), new Point(25, 14), new Point(17, 14) };
                    g.FillPolygon(b, bolt);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        private void AddLabel(string text, int x, int y)
        {
            this.Controls.Add(new Label() { Text = text, Location = new Point(x, y), ForeColor = textMuted, AutoSize = true });
        }

        private NumericUpDown CreateDarkNumeric(int x, int y, int min, int max, int val)
        {
            return new NumericUpDown()
            {
                Location = new Point(x, y),
                Minimum = min,
                Maximum = max,
                Value = val,
                Width = 140,
                BackColor = panelDark,
                ForeColor = textLight,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        private ComboBox CreateDarkCombo(int x, int y)
        {
            return new ComboBox()
            {
                Location = new Point(x, y),
                Width = 140,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = panelDark,
                ForeColor = textLight,
                FlatStyle = FlatStyle.Flat
            };
        }

        private void StartPickingPosition(object sender, EventArgs e)
        {
            isPickingPos = true;
            pickPosButton.Text = $"Жми {hotkeySelect.SelectedItem}...";
            pickPosButton.BackColor = accentRed;
            statusLabel.Text = $"● Наведи курсор и нажми {hotkeySelect.SelectedItem}";
            statusLabel.ForeColor = accentBlue;
        }

        private void UpdateHotkey()
        {
            UnregisterHotKey(this.Handle, HOTKEY_ID);
            currentHotkey = (uint)(0x70 + hotkeySelect.SelectedIndex);
            RegisterHotKey(this.Handle, HOTKEY_ID, 0, currentHotkey);
            if (!isRunning) toggleButton.Text = $"СТАРТ  [ {hotkeySelect.SelectedItem} ]";
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            if (fixedPosCheck.Checked)
            {
                SetCursorPos(savedPoint.X, savedPoint.Y);
            }

            PerformClick();
            clickCount++;
            counterLabel.Text = $"Кликов: {clickCount}";

            int maxClicks = (int)maxClicksInput.Value;
            if (maxClicks > 0 && clickCount >= maxClicks)
            {
                ToggleClicker();
                return;
            }

            int baseInterval = (int)intervalInput.Value;
            int offset = (int)randomOffsetInput.Value;
            if (offset > 0)
            {
int nextInterval = baseInterval + rng.Next(-offset, offset + 1);
clickTimer.Interval = Math.Max(5, nextInterval);
}
}
private void PerformClick()
{
switch (mouseButtonSelect.SelectedIndex)
{
case 0: mouse_event(MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_LEFTUP, 0, 0, 0, 0); break;
case 1: mouse_event(MOUSEEVENTF_RIGHTDOWN | MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0); break;
case 2: mouse_event(MOUSEEVENTF_MIDDLEDOWN | MOUSEEVENTF_MIDDLEUP, 0, 0, 0, 0); break;
}
}
private void ToggleClicker()
{
isRunning = !isRunning;
string keyName = hotkeySelect.SelectedItem.ToString();
if (isRunning)
{
clickCount = 0;
counterLabel.Text = "Кликов: 0";
clickTimer.Interval = (int)intervalInput.Value;
clickTimer.Start();
toggleButton.Text = $"СТОП  [ {keyName} ]";
toggleButton.BackColor = accentRed;
toggleButton.ForeColor = Color.White;
statusLabel.Text = "● Работает";
statusLabel.ForeColor = accentGreen;
}
else
{
clickTimer.Stop();
toggleButton.Text = $"СТАРТ  [ {keyName} ]";
toggleButton.BackColor = accentGreen;
toggleButton.ForeColor = Color.FromArgb(15, 15, 20);
statusLabel.Text = "● Остановлен";
statusLabel.ForeColor = accentRed;
}
}
protected override void WndProc(ref Message m)
{
if (m.Msg == 0x0312 && m.WParam.ToInt32() == HOTKEY_ID)
{
if (isPickingPos)
{
savedPoint = Cursor.Position;
fixedPosCheck.Text = $"Точка (X: {savedPoint.X}, Y: {savedPoint.Y})";
fixedPosCheck.Checked = true;
isPickingPos = false;
pickPosButton.Text = "Выбрать";
pickPosButton.BackColor = accentBlue;
statusLabel.Text = "● Точка сохранена";
statusLabel.ForeColor = accentGreen;
}
else
{
ToggleClicker();
}
}
base.WndProc(ref m);
}
protected override void OnFormClosing(FormClosingEventArgs e)
{
UnregisterHotKey(this.Handle, HOTKEY_ID);
base.OnFormClosing(e);
}
}
}