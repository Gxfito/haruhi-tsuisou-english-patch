// The patcher window. The title logo is embedded (assets/logo.png); the header picture and the
// game card come from PIC1.PNG and ICON0.PNG in the player's own game folder.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace HaruhiPatcher
{
    static class Theme
    {
        public static readonly Color Navy = Color.FromArgb(28, 38, 84);       // North High sailor collar
        public static readonly Color NavyLight = Color.FromArgb(52, 70, 140);
        public static readonly Color Sky = Color.FromArgb(236, 243, 255);
        public static readonly Color Yellow = Color.FromArgb(255, 210, 63);   // the ribbon
        public static readonly Color YellowDark = Color.FromArgb(232, 172, 20);
        public static readonly Color Red = Color.FromArgb(214, 64, 69);       // the armband
        public static readonly Color Ink = Color.FromArgb(34, 40, 64);
        public static readonly Color Muted = Color.FromArgb(110, 118, 145);

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static PointF[] Star(float cx, float cy, float outer, float inner, float rotation)
        {
            PointF[] pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = rotation + Math.PI * i / 5 - Math.PI / 2;
                float r = (i % 2 == 0) ? outer : inner;
                pts[i] = new PointF(cx + (float)(Math.Cos(a) * r), cy + (float)(Math.Sin(a) * r));
            }
            return pts;
        }

        // The yellow hair ribbon: two loops and two tails around a knot.
        public static void DrawRibbon(Graphics g, float cx, float cy, float size)
        {
            using (SolidBrush fill = new SolidBrush(Yellow))
            using (SolidBrush shade = new SolidBrush(YellowDark))
            using (Pen edge = new Pen(Color.FromArgb(150, 110, 10), Math.Max(1f, size / 28)))
            {
                foreach (int side in new int[] { -1, 1 })
                {
                    PointF[] tail = {
                        new PointF(cx, cy), new PointF(cx + side * size * 0.30f, cy + size * 0.95f),
                        new PointF(cx + side * size * 0.48f, cy + size * 0.80f), new PointF(cx + side * size * 0.12f, cy) };
                    g.FillPolygon(shade, tail); g.DrawPolygon(edge, tail);
                    using (GraphicsPath loop = new GraphicsPath())
                    {
                        loop.AddBezier(cx, cy, cx + side * size * 0.55f, cy - size * 0.75f,
                                       cx + side * size * 1.05f, cy - size * 0.15f, cx + side * size * 0.95f, cy + size * 0.18f);
                        loop.AddBezier(cx + side * size * 0.95f, cy + size * 0.18f, cx + side * size * 0.75f, cy + size * 0.45f,
                                       cx + side * size * 0.30f, cy + size * 0.25f, cx, cy);
                        g.FillPath(fill, loop); g.DrawPath(edge, loop);
                    }
                }
                RectangleF knot = new RectangleF(cx - size * 0.16f, cy - size * 0.17f, size * 0.32f, size * 0.34f);
                using (GraphicsPath k = RoundRect(knot, size * 0.08f)) { g.FillPath(shade, k); g.DrawPath(edge, k); }
            }
        }
    }

    class ThemedButton : Control
    {
        public bool Primary = true;
        bool hover, down;

        public ThemedButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            float lift = (down || !Enabled) ? 0 : Height * 0.06f;
            RectangleF body = new RectangleF(1, 1, Width - 3, Height - 3 - Height * 0.06f);
            Color top, bottom, text;
            if (!Enabled) { top = Color.FromArgb(214, 218, 230); bottom = top; text = Theme.Muted; }
            else if (Primary) { top = hover ? Color.FromArgb(255, 224, 110) : Theme.Yellow; bottom = Theme.YellowDark; text = Theme.Navy; }
            else { top = hover ? Theme.NavyLight : Color.FromArgb(70, 88, 160); bottom = Theme.Navy; text = Color.White; }

            RectangleF shadow = body; shadow.Offset(0, Height * 0.06f);
            using (GraphicsPath sp = Theme.RoundRect(shadow, Height * 0.22f))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(70, Theme.Navy))) g.FillPath(sb, sp);
            body.Offset(0, Height * 0.06f - lift);
            using (GraphicsPath p = Theme.RoundRect(body, Height * 0.22f))
            using (LinearGradientBrush b = new LinearGradientBrush(body, top, bottom, 90f))
            using (Pen edge = new Pen(Color.FromArgb(90, Theme.Navy), 1.2f))
            {
                g.FillPath(b, p);
                g.DrawPath(edge, p);
            }
            TextRenderer.DrawText(g, Text, Font, Rectangle.Round(body), text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    class StarProgressBar : Control
    {
        double value;
        public double Value { get { return value; } set { this.value = Math.Max(0, Math.Min(1, value)); Invalidate(); } }

        public StarProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF track = new RectangleF(1, 1, Width - 3, Height - 3);
            float r = track.Height / 2;
            using (GraphicsPath p = Theme.RoundRect(track, r))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(222, 229, 245)))
            using (Pen edge = new Pen(Color.FromArgb(150, Theme.Navy), 1.2f))
            {
                g.FillPath(b, p);
                if (value > 0)
                {
                    RectangleF fill = track;
                    fill.Width = Math.Max(track.Height, (float)(track.Width * value));
                    using (GraphicsPath fp = Theme.RoundRect(fill, r))
                    using (LinearGradientBrush fb = new LinearGradientBrush(fill, Theme.Yellow, Color.FromArgb(255, 150, 40), 0f))
                        g.FillPath(fb, fp);
                    float sx = Math.Min(track.Right - r, track.X + fill.Width - r);
                    using (SolidBrush star = new SolidBrush(Color.White))
                    using (Pen se = new Pen(Theme.Navy, 1.2f))
                    {
                        PointF[] pts = Theme.Star(sx, track.Y + r, r * 0.8f, r * 0.34f, 0);
                        g.FillPolygon(star, pts);
                        g.DrawPolygon(se, pts);
                    }
                }
                g.DrawPath(edge, p);
            }
        }
    }

    public class MainForm : Form
    {
        readonly float k;                  // DPI scale
        PatchFile patch;
        string patchError;
        Image gameIcon;
        readonly Image titleLogo = LoadTitleLogo();   // the title-screen logo, embedded in the exe
        Bitmap headerPic;    // the player's PIC1.PNG, scaled to the header
        Image customBackground;
        TextBox folderBox;
        ThemedButton browseButton, patchButton, restoreButton;
        CheckBox keepBackup;
        StarProgressBar progress;
        Label status;
        bool busy;
        readonly Font titleFont, smallTitleFont, bodyFont, boldFont, buttonFont, bigButtonFont;

        int S(float v) { return (int)Math.Round(v * k); }

        public MainForm()
        {
            using (Graphics g = CreateGraphics()) k = g.DpiX / 96f;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Haruhi Suzumiya no Tsuisou - English Patcher";
            ClientSize = new Size(S(820), S(540));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Sky;
            DoubleBuffered = true;
            Icon = MakeIcon();
            AllowDrop = true;

            titleFont = new Font("Segoe UI Black", 30f, FontStyle.Bold, GraphicsUnit.Pixel);
            smallTitleFont = new Font("Segoe UI Semibold", 15f * k, FontStyle.Regular, GraphicsUnit.Pixel);
            bodyFont = new Font("Segoe UI", 13.5f * k, FontStyle.Regular, GraphicsUnit.Pixel);
            boldFont = new Font("Segoe UI Semibold", 13.5f * k, FontStyle.Regular, GraphicsUnit.Pixel);
            buttonFont = new Font("Segoe UI Semibold", 14f * k, FontStyle.Regular, GraphicsUnit.Pixel);
            bigButtonFont = new Font("Segoe UI Black", 21f * k, FontStyle.Bold, GraphicsUnit.Pixel);
            Font = bodyFont;

            folderBox = new TextBox();
            folderBox.Font = new Font("Segoe UI", 14f * k, FontStyle.Regular, GraphicsUnit.Pixel);
            folderBox.Bounds = new Rectangle(S(372), S(226), S(306), S(28));
            folderBox.TextChanged += delegate { OnFolderChanged(); };
            Controls.Add(folderBox);

            browseButton = new ThemedButton();
            browseButton.Primary = false;
            browseButton.Text = "Browse...";
            browseButton.Font = buttonFont;
            browseButton.Bounds = new Rectangle(S(688), S(220), S(108), S(38));
            browseButton.Click += delegate { Browse(); };
            Controls.Add(browseButton);

            keepBackup = new CheckBox();
            keepBackup.Text = "Keep the Japanese files so I can undo the patch";
            keepBackup.Checked = true;
            keepBackup.BackColor = Color.Transparent;
            keepBackup.ForeColor = Theme.Ink;
            keepBackup.Font = bodyFont;
            keepBackup.Bounds = new Rectangle(S(372), S(268), S(424), S(26));
            Controls.Add(keepBackup);

            patchButton = new ThemedButton();
            patchButton.Text = "PATCH THE GAME!";
            patchButton.Font = bigButtonFont;
            patchButton.Bounds = new Rectangle(S(372), S(310), S(276), S(62));
            patchButton.Click += delegate { Run(false); };
            Controls.Add(patchButton);

            restoreButton = new ThemedButton();
            restoreButton.Primary = false;
            restoreButton.Text = "Undo patch";
            restoreButton.Font = buttonFont;
            restoreButton.Bounds = new Rectangle(S(658), S(316), S(138), S(50));
            restoreButton.Click += delegate { Run(true); };
            Controls.Add(restoreButton);

            progress = new StarProgressBar();
            progress.Bounds = new Rectangle(S(24), S(404), S(772), S(26));
            Controls.Add(progress);

            status = new Label();
            status.BackColor = Color.Transparent;
            status.ForeColor = Theme.Ink;
            status.Font = boldFont;
            status.Bounds = new Rectangle(S(24), S(436), S(772), S(48));
            Controls.Add(status);

            DragEnter += delegate(object s, DragEventArgs e) { if (e.Data.GetDataPresent(DataFormats.FileDrop) && !busy) e.Effect = DragDropEffects.Copy; };
            DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (items != null && items.Length > 0) folderBox.Text = Directory.Exists(items[0]) ? items[0] : Path.GetDirectoryName(items[0]);
            };

            LoadPatchAndBackground();
            OnFolderChanged();
        }

        void LoadPatchAndBackground()
        {
            string dir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            string[] found = Directory.GetFiles(dir, "*.hpatch");
            if (found.Length == 0) patchError = "The .hpatch file is missing. Keep it in the same folder as this program.";
            else
            {
                try { patch = PatchFile.Load(found[0]); }
                catch (Exception ex) { patchError = "Could not read " + Path.GetFileName(found[0]) + ": " + ex.Message; }
            }
            // Optional: drop a background.png/jpg next to the exe to theme it with your own picture.
            foreach (string name in new string[] { "background.png", "background.jpg" })
            {
                string p = Path.Combine(dir, name);
                if (File.Exists(p)) { try { customBackground = LoadImage(p); } catch (Exception) { } break; }
            }
        }

        static Image LoadImage(string path)
        {
            using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(path))) return new Bitmap(Image.FromStream(ms));
        }

        string GameRoot() { return Patcher.FindGameRoot(folderBox.Text); }

        void OnFolderChanged()
        {
            if (gameIcon != null) { gameIcon.Dispose(); gameIcon = null; }
            if (headerPic != null) { headerPic.Dispose(); headerPic = null; }
            string root = GameRoot();
            bool ok = false, backup = false;
            if (patch == null)
                SetStatus(patchError, true);
            else if (folderBox.Text.Trim().Length == 0)
                SetStatus("Pick your game folder (the one with PS3_GAME inside), or drag it onto this window.", false);
            else if (root == null)
                SetStatus("No PS3_GAME folder found there. Choose the game folder that contains PS3_GAME.", true);
            else if (!Patcher.IsRightGame(root))
                SetStatus("That is a different game. This patch is for Suzumiya Haruhi no Tsuisou (" + Patcher.TitleId + ").", true);
            else
            {
                ok = true;
                backup = new Patcher(patch, root).HasBackup();
                string icon = Patcher.GameIconPath(root);
                if (icon != null) { try { gameIcon = LoadImage(icon); } catch (Exception) { } }
                string pic = Path.Combine(root, "PS3_GAME", "PIC1.PNG");
                if (File.Exists(pic))
                {
                    try
                    {
                        using (Image full = LoadImage(pic))
                        {
                            headerPic = new Bitmap(ClientSize.Width, HeaderHeight);
                            using (Graphics hg = Graphics.FromImage(headerPic))
                            {
                                hg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                DrawCover(hg, full, new Rectangle(0, 0, headerPic.Width, headerPic.Height));
                            }
                        }
                    }
                    catch (Exception) { }
                }
                SetStatus("Game found! Press the big button to patch it.", false);
            }
            patchButton.Enabled = ok && !busy;
            restoreButton.Enabled = ok && backup && !busy;
            Invalidate();
        }

        void SetStatus(string text, bool error)
        {
            status.Text = text;
            status.ForeColor = error ? Theme.Red : Theme.Ink;
        }

        void Browse()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = "Choose the Suzumiya Haruhi no Tsuisou folder (the one that contains PS3_GAME).";
                d.ShowNewFolderButton = false;
                if (Directory.Exists(folderBox.Text)) d.SelectedPath = folderBox.Text;
                if (d.ShowDialog(this) == DialogResult.OK) folderBox.Text = d.SelectedPath;
            }
        }

        void Run(bool restore)
        {
            string root = GameRoot();
            if (root == null || patch == null || busy) return;
            if (restore && MessageBox.Show(this, "Put the original Japanese files back and remove the English patch?",
                    "Undo patch", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            bool keep = keepBackup.Checked;
            SetBusy(true);
            progress.Value = 0;
            Patcher p = new Patcher(patch, root);
            p.Progress = delegate(double f, string m) { BeginInvoke((MethodInvoker)delegate { progress.Value = f; SetStatus(m, false); }); };
            Thread t = new Thread(delegate()
            {
                string error = null;
                try { if (restore) p.Restore(); else p.Apply(keep); }
                catch (PatchException ex) { error = ex.Message; }
                catch (Exception ex) { error = "Something went wrong: " + ex.Message; }
                BeginInvoke((MethodInvoker)delegate { Finished(restore, error); });
            });
            t.IsBackground = true;
            t.Start();
        }

        void Finished(bool restore, string error)
        {
            SetBusy(false);
            OnFolderChanged();
            if (error != null)
            {
                SetStatus(error.Replace("\n\n", " "), true);
                MessageBox.Show(this, error, "Patch not applied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            progress.Value = 1;
            if (restore)
                SetStatus("The game is back to Japanese.", false);
            else
            {
                SetStatus("Done! The game is in English now. Have fun at the North High culture festival!", false);
                MessageBox.Show(this, "The English patch is installed.\n\nPlay it in RPCS3, or copy the game folder to your PS3 (HEN or CFW).",
                    "Patch installed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        void SetBusy(bool b)
        {
            busy = b;
            folderBox.Enabled = !b;
            browseButton.Enabled = !b;
            keepBackup.Enabled = !b;
            patchButton.Enabled = !b;
            restoreButton.Enabled = !b;
            UseWaitCursor = b;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            Rectangle all = ClientRectangle;

            using (LinearGradientBrush bg = new LinearGradientBrush(all, Color.White, Theme.Sky, 90f)) g.FillRectangle(bg, all);
            if (customBackground != null)
            {
                DrawCover(g, customBackground, all);
                using (SolidBrush veil = new SolidBrush(Color.FromArgb(185, Theme.Sky))) g.FillRectangle(veil, all);
            }

            // Header: the game's PIC1.PNG under a navy veil once a game is chosen, plain navy before that.
            Rectangle head = new Rectangle(0, 0, all.Width, HeaderHeight);
            if (headerPic != null)
            {
                g.DrawImage(headerPic, head);
                using (LinearGradientBrush veil = new LinearGradientBrush(head, Color.FromArgb(230, Theme.Navy), Color.FromArgb(70, Theme.Navy), 0f))
                    g.FillRectangle(veil, head);
            }
            else
            {
                using (LinearGradientBrush hb = new LinearGradientBrush(head, Theme.NavyLight, Theme.Navy, 90f)) g.FillRectangle(hb, head);
                Random rnd = new Random(7);
                for (int i = 0; i < 22; i++)
                {
                    float x = (float)rnd.NextDouble() * all.Width, y = (float)rnd.NextDouble() * (head.Height - S(30));
                    float r = S(2 + (float)rnd.NextDouble() * 5);
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(50 + rnd.Next(120), 255, 255, 255)))
                        g.FillPolygon(sb, Theme.Star(x, y, r, r * 0.42f, (float)rnd.NextDouble()));
                }
            }
            using (Pen stripe = new Pen(Color.FromArgb(235, 255, 255, 255), S(3)))
            {
                g.DrawLine(stripe, 0, head.Bottom - S(14), all.Width, head.Bottom - S(14));
                g.DrawLine(stripe, 0, head.Bottom - S(6), all.Width, head.Bottom - S(6));
            }

            float textX;
            if (titleLogo != null)
            {
                float lh = HeaderHeight - S(34), lw = lh * titleLogo.Width / titleLogo.Height;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(titleLogo, S(34), S(12), lw, lh);
                textX = S(34) + lw + S(30);
            }
            else
            {
                Theme.DrawRibbon(g, S(84), S(76), S(46));
                textX = S(150);
            }

            using (SolidBrush white = new SolidBrush(Color.White))
            using (SolidBrush yellow = new SolidBrush(Theme.Yellow))
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(140, 0, 0, 20)))
            using (Font big = new Font("Segoe UI Semibold", 36f * k, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font mid = new Font("Segoe UI", 20f * k, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.DrawString("The Reminiscences of", mid, shadow, textX + S(2), S(32));
                g.DrawString("The Reminiscences of", mid, white, textX, S(30));
                g.DrawString("Haruhi Suzumiya", big, shadow, textX + S(2), S(60));
                g.DrawString("Haruhi Suzumiya", big, white, textX - S(1), S(58));
                string sub = "English Patch" + (patch != null ? " v" + patch.Version : "") + "  \u2744  Suzumiya Haruhi no Tsuisou (PS3)";
                g.DrawString(sub, smallTitleFont, yellow, textX + S(1), S(116));
            }

            // Game card: the player's own ICON0.PNG, or a placeholder.
            RectangleF card = new RectangleF(S(24), S(202), S(320), S(176));
            using (GraphicsPath cp = Theme.RoundRect(card, S(14)))
            {
                using (SolidBrush cs = new SolidBrush(Color.FromArgb(50, Theme.Navy)))
                {
                    RectangleF sh = card; sh.Offset(S(4), S(5));
                    using (GraphicsPath shp = Theme.RoundRect(sh, S(14))) g.FillPath(cs, shp);
                }
                if (gameIcon != null)
                {
                    Region old = g.Clip;
                    g.SetClip(cp);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(gameIcon, card);
                    g.Clip = old;
                }
                else
                {
                    using (LinearGradientBrush pb = new LinearGradientBrush(card, Color.White, Color.FromArgb(220, 230, 252), 90f)) g.FillPath(pb, cp);
                    Theme.DrawRibbon(g, card.X + card.Width / 2, card.Y + S(64), S(40));
                    using (StringFormat c = new StringFormat()) using (SolidBrush mb = new SolidBrush(Theme.Muted))
                    {
                        c.Alignment = StringAlignment.Center;
                        g.DrawString("Your game will show up here", boldFont, mb, new RectangleF(card.X, card.Y + S(124), card.Width, S(30)), c);
                    }
                }
                using (Pen cpen = new Pen(Theme.Navy, S(2))) g.DrawPath(cpen, cp);
            }

            using (SolidBrush ink = new SolidBrush(Theme.Ink))
                g.DrawString("Game folder", boldFont, ink, S(368), S(200));

            // Footer
            using (SolidBrush muted = new SolidBrush(Theme.Muted))
            {
                g.DrawString("Made by @gxfito on Twitter", boldFont, new SolidBrush(Theme.Navy), S(24), all.Height - S(46));
                g.DrawString("Unofficial fan translation. Not affiliated with the game's publishers or Sony.", bodyFont, muted, S(24), all.Height - S(26));
            }
        }

        int HeaderHeight { get { return S(178); } }

        static Image LoadTitleLogo()
        {
            using (Stream st = typeof(MainForm).Assembly.GetManifestResourceStream("HaruhiPatcher.logo.png"))
                return st == null ? null : new Bitmap(st);
        }

        static void DrawCover(Graphics g, Image img, Rectangle r)
        {
            float scale = Math.Max((float)r.Width / img.Width, (float)r.Height / img.Height);
            float w = img.Width * scale, h = img.Height * scale;
            g.DrawImage(img, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
        }

        static Icon MakeIcon()
        {
            using (Bitmap b = new Bitmap(64, 64))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (SolidBrush n = new SolidBrush(Theme.Navy)) g.FillEllipse(n, 2, 2, 60, 60);
                    Theme.DrawRibbon(g, 32, 30, 24);
                }
                return Icon.FromHandle(b.GetHicon());
            }
        }
    }
}
