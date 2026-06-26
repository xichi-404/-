using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DesktopPet;

public class PetForm : Form
{
    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();
    [DllImport("user32.dll")]
    private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
    private const int WM_NCLBUTTONDOWN = 0x00A1;
    private const int HTCAPTION = 2;

    private readonly PictureBox _petBox = new()
    {
        BackColor = Color.Magenta,
        SizeMode = PictureBoxSizeMode.AutoSize,
    };

    private readonly string[] _phrases =
    {
        "主人在忙什么呢？",
        "主人有认真工作吗？",
        "必要的时候就放松一下吧。",
    };

    private readonly Random _rng = new();
    private readonly System.Windows.Forms.Timer _countdownTimer = new() { Interval = 1000 };

    private Image _normalImage = null!;
    private Image _speakingImage = null!;
    private int _countdownSeconds;
    private Point _mouseDownPos;
    private bool _isDragging;

    public PetForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        DoubleBuffered = true;
        KeyPreview = true;
        Text = "桌面宠物";

        LoadPetImages();
        _petBox.Image = _normalImage;

        Controls.Add(_petBox);
        ClientSize = _petBox.Size;

        _petBox.MouseDown += PetBox_MouseDown;
        _petBox.MouseMove += PetBox_MouseMove;
        _petBox.MouseUp += PetBox_MouseUp;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        _countdownTimer.Tick += CountdownTimer_Tick;
    }

    private void LoadPetImages()
    {
        string baseDir = AppContext.BaseDirectory;
        _normalImage = LoadImageOrPlaceholder(
            Path.Combine(baseDir, "assets", "62.gif"),
            Path.Combine(baseDir, "assets", "62.png"),
            Path.Combine(baseDir, "62.gif"),
            Path.Combine(baseDir, "62.png"));

        _speakingImage = LoadImageOrPlaceholderCore(
            true,
            Path.Combine(baseDir, "assets", "61.gif"),
            Path.Combine(baseDir, "assets", "61.png"),
            Path.Combine(baseDir, "61.gif"),
            Path.Combine(baseDir, "61.png"));
    }

    private static Image LoadImageOrPlaceholder(params string[] paths)
        => LoadImageOrPlaceholderCore(false, paths);

    private static Image LoadImageOrPlaceholderCore(bool makeSpeakingPlaceholder, params string[] paths)
    {
        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                return Image.FromFile(path);
            }
        }
        return makeSpeakingPlaceholder ? CreateSpeakingPlaceholder() : CreatePlaceholder();
    }

    private static Image CreatePlaceholder()
    {
        const int size = 160;
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Magenta);

        using var body = new SolidBrush(Color.FromArgb(255, 255, 192, 203));
        g.FillEllipse(body, 10, 10, size - 20, size - 20);

        using var eye = new SolidBrush(Color.Black);
        g.FillEllipse(eye, 50, 60, 18, 22);
        g.FillEllipse(eye, 92, 60, 18, 22);
        g.FillEllipse(Brushes.White, 54, 64, 6, 6);
        g.FillEllipse(Brushes.White, 96, 64, 6, 6);

        using var pen = new Pen(Color.Black, 2);
        g.DrawArc(pen, 50, 80, 60, 40, 20, 140);

        return bmp;
    }

    private static Image CreateSpeakingPlaceholder()
    {
        const int size = 160;
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Magenta);

        using var body = new SolidBrush(Color.FromArgb(255, 255, 192, 203));
        g.FillEllipse(body, 10, 10, size - 20, size - 20);

        using var eye = new SolidBrush(Color.Black);
        g.FillEllipse(eye, 50, 60, 18, 22);
        g.FillEllipse(eye, 92, 60, 18, 22);
        g.FillEllipse(Brushes.White, 54, 64, 6, 6);
        g.FillEllipse(Brushes.White, 96, 64, 6, 6);

        // 张开的嘴(椭圆)
        using var mouth = new SolidBrush(Color.FromArgb(255, 200, 50, 80));
        g.FillEllipse(mouth, 60, 95, 40, 28);
        using var inner = new SolidBrush(Color.FromArgb(255, 255, 120, 140));
        g.FillEllipse(inner, 66, 100, 28, 16);

        return bmp;
    }

    private void PetBox_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _mouseDownPos = e.Location;
            _isDragging = false;
        }
        else if (e.Button == MouseButtons.Right)
        {
            StartCountdownPrompt();
        }
    }

    private void PetBox_MouseMove(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && !_isDragging)
        {
            int dx = Math.Abs(e.X - _mouseDownPos.X);
            int dy = Math.Abs(e.Y - _mouseDownPos.Y);
            if (dx > SystemInformation.DragSize.Width || dy > SystemInformation.DragSize.Height)
            {
                _isDragging = true;
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }
    }

    private void PetBox_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && !_isDragging)
        {
            OnPetClicked();
        }
    }

    private void OnPetClicked()
    {
        string text = _phrases[_rng.Next(_phrases.Length)];
        _petBox.Image = _speakingImage;
        ShowSpeechPopup(text, 2000);
    }

    private void ShowSpeechPopup(string text, int durationMs)
    {
        var popup = new SpeechPopupForm(text, durationMs);
        int x = Right - Width / 2 - popup.Width / 2;
        int y = Top - popup.Height - 8;
        if (y < 10) y = Top + Height + 8;
        if (x < 10) x = 10;
        if (x + popup.Width > Screen.PrimaryScreen!.WorkingArea.Width)
            x = Screen.PrimaryScreen.WorkingArea.Width - popup.Width - 10;
        popup.StartPosition = FormStartPosition.Manual;
        popup.Location = new Point(x, y);
        popup.Show(this);
        popup.FormClosed += (_, _) =>
        {
            if (_petBox.Image == _speakingImage)
                _petBox.Image = _normalImage;
        };
    }

    private void StartCountdownPrompt()
    {
        if (_countdownTimer.Enabled)
        {
            var stopNow = MessageBox.Show(
                $"当前正在倒计时，还剩 {_countdownSeconds} 秒。\n要取消并重新设置吗？",
                "倒计时",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (stopNow != DialogResult.Yes) return;
            _countdownTimer.Stop();
        }

        using var dialog = new CountdownInputForm();
        var result = dialog.ShowDialog(this);
        if (result != DialogResult.OK || dialog.Minutes <= 0) return;

        _countdownSeconds = dialog.Minutes * 60;
        _countdownTimer.Start();

        ShowSpeechPopup($"好的，{dialog.Minutes} 分钟后叫你~", 1500);
    }

    private void CountdownTimer_Tick(object? sender, EventArgs e)
    {
        _countdownSeconds--;
        if (_countdownSeconds <= 0)
        {
            _countdownTimer.Stop();
            ShowSpeechPopup("时间到啦！", 3000);

            MessageBox.Show(this, "时间到啦！", "倒计时结束",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}

internal class SpeechPopupForm : Form
{
    private readonly System.Windows.Forms.Timer _closeTimer = new();

    public SpeechPopupForm(string text, int durationMs)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Color.White;
        Font = new Font("Microsoft YaHei UI", 11F);

        var label = new Label
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(14, 10, 14, 10),
        };
        Controls.Add(label);

        using (var g = CreateGraphics())
        {
            var size = TextRenderer.MeasureText(g, text, Font,
                new Size(300, 0),
                TextFormatFlags.WordBreak);
            ClientSize = new Size(size.Width + 28, size.Height + 20);
            label.SetBounds(14, 10, size.Width, size.Height);
        }

        _closeTimer.Interval = durationMs;
        _closeTimer.Tick += (_, _) =>
        {
            _closeTimer.Stop();
            Close();
        };
        _closeTimer.Start();
    }
}

internal class CountdownInputForm : Form
{
    private readonly NumericUpDown _numMinutes = new()
    {
        Minimum = 1,
        Maximum = 999,
        Value = 25,
        Width = 80,
        Left = 100,
        Top = 18,
    };

    private readonly Button _okBtn = new()
    {
        Text = "开始",
        DialogResult = DialogResult.OK,
        Width = 70,
        Height = 28,
        Left = 40,
        Top = 60,
    };

    private readonly Button _cancelBtn = new()
    {
        Text = "取消",
        DialogResult = DialogResult.Cancel,
        Width = 70,
        Height = 28,
        Left = 130,
        Top = 60,
    };

    public int Minutes => (int)_numMinutes.Value;

    public CountdownInputForm()
    {
        Text = "设置倒计时";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(240, 100);
        AcceptButton = _okBtn;
        CancelButton = _cancelBtn;

        Controls.Add(new Label
        {
            Text = "分钟数:",
            Left = 30,
            Top = 22,
            AutoSize = true,
        });
        Controls.Add(_numMinutes);
        Controls.Add(_okBtn);
        Controls.Add(_cancelBtn);
    }
}
