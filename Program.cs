using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
using Mutex = System.Threading.Mutex;
using AbandonedMutexException = System.Threading.AbandonedMutexException;
using Microsoft.Win32;

namespace NativeVcrdbCrosshair
{
    public static class Program
    {
        // --- DPI farkındalığı ---
        // Süreç DPI-aware olmazsa Windows
        // pencereyi mantıksal çözünürlükte oluşturup fiziksel piksellere
        // bitmap olarak GERER (%125/%150 ölçeklemede ×1.25/×1.5). Bu kesirli
        // germe, crosshair çizgilerini yarım piksele oturtur; çizgiler bulanır,
        // merkezden kayar ve karşılıklı kollar birbirine göre kayık görünür.
        // Aşağıdaki çağrılar süreci fiziksel piksellerle 1:1 eşler.
        private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        // shcore.dll (Windows 8.1+) -- PROCESS_PER_MONITOR_DPI_AWARE = 2
        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private static void EnableDpiAwareness()
        {
            // En iyi destekten en eskiye doğru dene; biri tutarsa çık.
            try { if (SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2)) return; }
            catch { }
            try { if (SetProcessDpiAwareness(2) == 0) return; }
            catch { }
            try { SetProcessDPIAware(); }
            catch { }
        }

        [STAThread]
        public static void Main()
        {
            EnableDpiAwareness();      // pencere oluşturulmadan ÖNCE çağrılmalı
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var instance = new Mutex(false, @"Local\VCRDB.Crosshair"))
            {
                bool acquired;
                try { acquired = instance.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired)
                {
                    var config = ConfigManager.Load();
                    UiText.UseEnglish = config.EnglishUi;
                    Theme.ApplyAccent(config.Accent);
                    Glass.Material = config.Material;
                    DarkMessage.Show(UiText.Get("Crosshair zaten açık. Bildirim alanındaki simgeyi kullan."), "VCRDB Crosshair");
                    return;
                }
                try { using (var form = new MainForm()) Application.Run(form); }
                finally { instance.ReleaseMutex(); }
            }
        }
    }

    // ============================================================
    //  TEMA / RENK
    // ============================================================
    public enum AccentTheme { Orange, Purple, Cyan, Burgundy }

    public static class Theme
    {
        internal static readonly Font NavFont = new Font("Segoe UI Semibold", 14f, GraphicsUnit.Pixel);
        internal static readonly Font BodyFont = new Font("Segoe UI", 14f, GraphicsUnit.Pixel);
        internal static readonly Font ButtonFont = new Font("Segoe UI Semibold", 13f, GraphicsUnit.Pixel);
        internal static readonly Font SmallFont = new Font("Segoe UI Semibold", 11.5f, GraphicsUnit.Pixel);
        internal static readonly Font DataFont = new Font("Consolas", 13f, GraphicsUnit.Pixel);
        internal static readonly Font HeadingFont = new Font("Segoe UI Semibold", 25f, GraphicsUnit.Pixel);
        public static Color Accent;
        public static Color AccentInk;
        public static Color AccentHover;
        public static Color AccentPressed;
        public static Color Bg;
        public static Color BgPanel;
        public static Color BgPanelAlt;
        public static Color BgCard;
        public static Color Text;
        public static Color TextDim;
        public static Color Track;
        public static Color Border;
        public static AccentTheme Current;

        static Theme()
        {
            ApplyAccent(AccentTheme.Burgundy);
        }

        public static void ApplyAccent(AccentTheme t)
        {
            Current = t;
            Bg = Color.FromArgb(33, 18, 28);
            BgPanel = Color.FromArgb(40, 22, 33);
            BgPanelAlt = Color.FromArgb(54, 31, 46);
            BgCard = Color.FromArgb(69, 35, 51);
            Text = Color.FromArgb(253, 242, 248);
            TextDim = Color.FromArgb(203, 181, 194);
            Track = Color.FromArgb(94, 58, 77);
            Border = Color.FromArgb(79, 42, 59);
            Accent = AccentColor(t);
            AccentInk = Anim.LerpColor(Accent, Color.White, 0.14f);
            AccentHover = Anim.LerpColor(Accent, Color.White, 0.18f);
            AccentPressed = Anim.LerpColor(Accent, Bg, 0.13f);
        }

        internal static void ApplyDialogFrame(IntPtr window)
        {
            if (SystemInformation.HighContrast) return;

            const int ImmersiveDarkMode = 20, BorderColor = 34, CaptionColor = 35, TextColor = 36;
            int dark = 1;
            if (DwmSetWindowAttribute(window, ImmersiveDarkMode, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(window, 19, ref dark, sizeof(int));
            SetFrameColor(window, BorderColor, Border);
            SetFrameColor(window, CaptionColor, BgPanel);
            SetFrameColor(window, TextColor, Text);
        }

        private static void SetFrameColor(IntPtr window, int attribute, Color color)
        {
            int value = ColorTranslator.ToWin32(color);
            DwmSetWindowAttribute(window, attribute, ref value, sizeof(int));
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr window, string subApp, string subIdList);

        /// <summary>Gives a scrolling container dark Windows scrollbars instead of the light default.</summary>
        internal static void DarkScrollbars(Control control)
        {
            control.HandleCreated += delegate
            {
                if (!SystemInformation.HighContrast) SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            };
        }

        public static Color AccentColor(AccentTheme t)
        {
            switch (t)
            {
                case AccentTheme.Orange: return Color.FromArgb(255, 168, 100);
                case AccentTheme.Purple: return Color.FromArgb(184, 157, 255);
                case AccentTheme.Cyan: return Color.FromArgb(100, 219, 240);
                default: return Color.FromArgb(240, 171, 197);
            }
        }
    }

    // ============================================================
    //  ANIMASYON YARDIMCISI
    // ============================================================
    public static class Anim
    {
        internal static bool ReduceMotion;
        internal static int Fps = 30;
        internal static bool AnimateUi { get { return !ReduceMotion && SystemInformation.IsMenuAnimationEnabled; } }
        internal static int Interval { get { return (1000 + Fps / 2) / Fps; } }

        // WinForms timer resolution varies. Use elapsed time so a lower cap does not slow the effect.
        internal static double NextPhase(double phase, ref int last)
        {
            int now = Environment.TickCount;
            int delta = unchecked(now - last);
            last = now;
            return (phase + delta * 0.0054) % (2 * Math.PI);
        }

        public static Color LerpColor(Color a, Color b, float t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }

    // ============================================================
    //  ÇİZİM YARDIMCILARI
    // ============================================================
    public static class Draw
    {
        public static GraphicsPath RoundRect(int x, int y, int w, int h, int r)
        {
            GraphicsPath path = new GraphicsPath();
            if (r <= 0 || w <= 0 || h <= 0) { path.AddRectangle(new Rectangle(x, y, Math.Max(1, w), Math.Max(1, h))); return path; }
            int d = r * 2;
            if (d > w) d = w;
            if (d > h) d = h;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void DrawGlyph(Graphics g, string key, Rectangle r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            using (SolidBrush b = new SolidBrush(c))
            using (Pen pen = new Pen(c, 1.55f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (key == "plus")
                {
                    g.DrawLine(pen, cx-6, cy, cx+6, cy);
                    g.DrawLine(pen, cx, cy-6, cx, cy+6);
                }
                else if (key == "check")
                    g.DrawLines(pen, new[] { new Point(cx-4,cy), new Point(cx-1,cy+3), new Point(cx+4,cy-3) });
                else if (key == "eye")
                {
                    using (var eye = new GraphicsPath())
                    {
                        eye.AddBezier(cx-8, cy, cx-4, cy-7, cx+4, cy-7, cx+8, cy);
                        eye.AddBezier(cx+8, cy, cx+4, cy+7, cx-4, cy+7, cx-8, cy);
                        g.DrawPath(pen, eye);
                    }
                    g.DrawEllipse(pen, cx-2, cy-2, 4, 4);
                }
                else if (key == "eye-off")
                {
                    g.DrawBezier(pen, cx-8,cy, cx-5,cy+5, cx-2,cy+6, cx+2,cy+5);
                    g.DrawBezier(pen, cx-2,cy-5, cx+2,cy-6, cx+5,cy-5, cx+8,cy);
                    g.DrawLine(pen, cx-8,cy, cx-6,cy-3);
                    g.DrawLine(pen, cx+8,cy, cx+6,cy+3);
                    g.DrawLine(pen, cx-7,cy-7, cx+7,cy+7);
                }
                else if (key == "contrast")
                {
                    g.DrawEllipse(pen, cx-7, cy-7, 14, 14);
                    g.FillPie(b, cx-7, cy-7, 14, 14, 90, 180);
                }
                else if (key == "star")
                {
                    PointF[] points = new PointF[10];
                    for (int i = 0; i < points.Length; i++)
                    {
                        double a = (i-2.5)*Math.PI/5;
                        int radius = i%2 == 0 ? 8 : 4;
                        points[i] = new PointF(cx+(float)Math.Cos(a)*radius, cy+(float)Math.Sin(a)*radius);
                    }
                    g.DrawPolygon(pen, points);
                }
                else if (key == "compare")
                {
                    using (var edge = RoundRect(cx-7, cy-6, 14, 12, 2)) g.DrawPath(pen, edge);
                    g.DrawLine(pen, cx, cy-6, cx, cy+6);
                }
                else if (key == "game")
                {
                    using (var pad = new GraphicsPath())
                    {
                        pad.AddBezier(cx-8,cy+3,cx-7,cy-5,cx-6,cy-6,cx-3,cy-5);
                        pad.AddLine(cx-3,cy-5,cx+3,cy-5);
                        pad.AddBezier(cx+3,cy-5,cx+6,cy-6,cx+7,cy-5,cx+8,cy+3);
                        pad.AddBezier(cx+8,cy+3,cx+8,cy+7,cx+6,cy+7,cx+3,cy+3);
                        pad.AddLine(cx+3,cy+3,cx-3,cy+3);
                        pad.AddBezier(cx-3,cy+3,cx-6,cy+7,cx-8,cy+7,cx-8,cy+3);
                        g.DrawPath(pen,pad);
                    }
                    g.DrawLine(pen, cx-5,cy-1,cx-2,cy-1);
                    g.DrawLine(pen, cx-3.5f,cy-2.5f,cx-3.5f,cy+.5f);
                    g.FillEllipse(b,cx+2,cy-1,2,2);
                    g.FillEllipse(b,cx+4,cy-3,2,2);
                }
                else if (key == "tag")
                {
                    g.DrawPolygon(pen, new[] {new Point(cx-7,cy-7),new Point(cx,cy-7),new Point(cx+7,cy),
                        new Point(cx,cy+7),new Point(cx-7,cy)});
                    g.FillEllipse(b,cx-5,cy-5,3,3);
                }
                else if (key == "upload")
                {
                    g.DrawLine(pen,cx,cy+2,cx,cy-7);
                    g.DrawLines(pen,new[] {new Point(cx-4,cy-3),new Point(cx,cy-7),new Point(cx+4,cy-3)});
                    g.DrawLines(pen,new[] {new Point(cx-7,cy+3),new Point(cx-7,cy+7),new Point(cx+7,cy+7),new Point(cx+7,cy+3)});
                }
                else if (key == "cross")
                {
                    g.DrawEllipse(pen, cx - 6, cy - 6, 12, 12);
                    g.DrawLine(pen, cx, cy - 9, cx, cy - 4);
                    g.DrawLine(pen, cx, cy + 9, cx, cy + 4);
                    g.DrawLine(pen, cx - 9, cy, cx - 4, cy);
                    g.DrawLine(pen, cx + 9, cy, cx + 4, cy);
                }
                else if (key == "undo" || key == "redo")
                {
                    int d = key == "undo" ? 1 : -1;
                    g.DrawLines(pen, new[] { new Point(cx - 2*d, cy - 8), new Point(cx - 6*d, cy - 4), new Point(cx - 2*d, cy) });
                    g.DrawLine(pen, cx - 6*d, cy - 4, cx + d, cy - 4);
                    g.DrawArc(pen, cx + d - 5, cy - 4, 10, 10, -90, 180*d);
                    g.DrawLine(pen, cx + d, cy + 6, cx - 5*d, cy + 6);
                }
                else if (key == "copy")
                {
                    g.DrawRectangle(pen, cx - 3, cy - 3, 10, 11);
                    g.DrawLines(pen, new[] { new Point(cx - 5, cy + 3), new Point(cx - 7, cy + 3),
                        new Point(cx - 7, cy - 7), new Point(cx + 3, cy - 7), new Point(cx + 3, cy - 5) });
                }
                else if (key == "tray")
                {
                    g.DrawLines(pen, new[] {new Point(cx-8, cy+2),new Point(cx-8, cy+6),new Point(cx+8, cy+6),new Point(cx+8, cy+2)});
                    g.DrawLine(pen, cx, cy - 8, cx, cy + 2);
                    g.DrawLines(pen, new[] {new Point(cx-4, cy-2), new Point(cx, cy+2), new Point(cx+4, cy-2)});
                }
                else if (key == "grid")
                {
                    int s = (r.Width - 4) / 2;
                    g.DrawRectangle(pen, r.X + 1, r.Y + 1, s - 2, s - 2);
                    g.DrawRectangle(pen, r.X + 1 + s, r.Y + 1, s - 2, s - 2);
                    g.DrawRectangle(pen, r.X + 1, r.Y + 1 + s, s - 2, s - 2);
                    g.DrawRectangle(pen, r.X + 1 + s, r.Y + 1 + s, s - 2, s - 2);
                }
                else if (key == "move")
                {
                    g.DrawLine(pen, cx, r.Y + 3, cx, r.Y + r.Height - 3);
                    g.DrawLine(pen, r.X + 3, cy, r.X + r.Width - 3, cy);
                    g.FillPolygon(b, new Point[] { new Point(cx, r.Y), new Point(cx - 4, r.Y + 5), new Point(cx + 4, r.Y + 5) });
                    g.FillPolygon(b, new Point[] { new Point(cx, r.Y + r.Height), new Point(cx - 4, r.Y + r.Height - 5), new Point(cx + 4, r.Y + r.Height - 5) });
                    g.FillPolygon(b, new Point[] { new Point(r.X, cy), new Point(r.X + 5, cy - 4), new Point(r.X + 5, cy + 4) });
                    g.FillPolygon(b, new Point[] { new Point(r.X + r.Width, cy), new Point(r.X + r.Width - 5, cy - 4), new Point(r.X + r.Width - 5, cy + 4) });
                }
                else if (key == "monitor")
                {
                    g.DrawRectangle(pen, r.X + 1, r.Y + 2, r.Width - 3, r.Height - 8);
                    g.FillRectangle(b, cx - 5, r.Y + r.Height - 3, 10, 2);
                }
                else if (key == "gear")
                {
                    int rad = r.Width / 2 - 4;
                    g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2, rad * 2);
                    g.FillEllipse(b, cx - 2, cy - 2, 4, 4);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        int x1 = cx + (int)(Math.Cos(a) * rad);
                        int y1 = cy + (int)(Math.Sin(a) * rad);
                        int x2 = cx + (int)(Math.Cos(a) * (rad + 3));
                        int y2 = cy + (int)(Math.Sin(a) * (rad + 3));
                        g.DrawLine(pen, x1, y1, x2, y2);
                    }
                }
                else if (key == "help")
                {
                    g.DrawEllipse(pen, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
                    using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
                        TextRenderer.DrawText(g, "?", f, new Rectangle(r.X, r.Y - 1, r.Width, r.Height), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }

    // ============================================================
    //  AYAR MODELİ
    // ============================================================
    public enum CenterShape { Square, Ring, Diamond }

    public class VcrdbSettings
    {
        public Color Color;
        public int Opacity;
        public bool OutlineShow;
        public int OutlineThick;

        public bool DotShow;
        public int DotThick;

        public bool InShow;
        public int InLen;
        public int InThick;
        public int InOff;

        public bool OutShow;
        public int OutLen;
        public int OutThick;
        public int OutOff;

        public int OffsetX;
        public int OffsetY;
        public int Scale;
        public bool TShape;
        public bool Pulse;
        public CenterShape Marker;
        public bool RoundedArms;
        public bool DoubleOutline;
        public int TopLength = 100, RightLength = 100, BottomLength = 100, LeftLength = 100;

        private static readonly HashSet<string> ShapeFields = new HashSet<string>
        {
            "Marker", "RoundedArms", "DoubleOutline", "TopLength", "RightLength", "BottomLength", "LeftLength"
        };

        public bool HasVisibleArms
        {
            get
            {
                return (InShow && InLen > 0 || OutShow && OutLen > 0)
                    && (LeftLength > 0 || RightLength > 0 || BottomLength > 0 || (!TShape && TopLength > 0));
            }
        }

        public VcrdbSettings()
        {
            Color = Color.FromArgb(255, 229, 220); Opacity = 255;
            OutlineShow = true; OutlineThick = 1;
            DotShow = false; DotThick = 2;
            InShow = true; InLen = 6; InThick = 2; InOff = 3;
            OutShow = false; OutLen = 2; OutThick = 2; OutOff = 10;
            OffsetX = 0; OffsetY = 0; Scale = 100; TShape = false; Pulse = false;
        }

        public VcrdbSettings Clone()
        {
            VcrdbSettings c = new VcrdbSettings();
            c.CopyFrom(this);
            return c;
        }

        public void CopyFrom(VcrdbSettings s)
        {
            Color = s.Color; Opacity = s.Opacity;
            OutlineShow = s.OutlineShow; OutlineThick = s.OutlineThick;
            DotShow = s.DotShow; DotThick = s.DotThick;
            InShow = s.InShow; InLen = s.InLen; InThick = s.InThick; InOff = s.InOff;
            OutShow = s.OutShow; OutLen = s.OutLen; OutThick = s.OutThick; OutOff = s.OutOff;
            OffsetX = s.OffsetX; OffsetY = s.OffsetY; Scale = s.Scale; TShape = s.TShape; Pulse = s.Pulse;
            Marker = s.Marker; RoundedArms = s.RoundedArms; DoubleOutline = s.DoubleOutline;
            TopLength = s.TopLength; RightLength = s.RightLength;
            BottomLength = s.BottomLength; LeftLength = s.LeftLength;
        }

        public string ToConfigString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Color=" + Color.ToArgb());
            sb.AppendLine("Opacity=" + Opacity);
            sb.AppendLine("OutlineShow=" + (OutlineShow ? 1 : 0));
            sb.AppendLine("OutlineThick=" + OutlineThick);
            sb.AppendLine("DotShow=" + (DotShow ? 1 : 0));
            sb.AppendLine("DotThick=" + DotThick);
            sb.AppendLine("InShow=" + (InShow ? 1 : 0));
            sb.AppendLine("InLen=" + InLen);
            sb.AppendLine("InThick=" + InThick);
            sb.AppendLine("InOff=" + InOff);
            sb.AppendLine("OutShow=" + (OutShow ? 1 : 0));
            sb.AppendLine("OutLen=" + OutLen);
            sb.AppendLine("OutThick=" + OutThick);
            sb.AppendLine("OutOff=" + OutOff);
            sb.AppendLine("OffsetX=" + OffsetX);
            sb.AppendLine("OffsetY=" + OffsetY);
            sb.AppendLine("Scale=" + Scale);
            sb.AppendLine("TShape=" + (TShape ? 1 : 0));
            sb.AppendLine("Pulse=" + (Pulse ? 1 : 0));
            sb.AppendLine("Marker=" + (int)Marker);
            sb.AppendLine("DoubleOutline=" + (DoubleOutline ? 1 : 0));
            sb.AppendLine("RoundedArms=" + (RoundedArms ? 1 : 0));
            sb.AppendLine("TopLength=" + TopLength);
            sb.AppendLine("RightLength=" + RightLength);
            sb.AppendLine("BottomLength=" + BottomLength);
            sb.AppendLine("LeftLength=" + LeftLength);
            return sb.ToString();
        }

        public static Dictionary<string, string> ParseKV(string txt)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            if (txt == null) return d;
            string[] lines = txt.Replace("\r", "").Split('\n');
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();
                d[k] = v;
            }
            return d;
        }

        public static int GetInt(Dictionary<string, string> d, string key, int def)
        {
            string v;
            if (d.TryGetValue(key, out v))
            {
                int n;
                if (int.TryParse(v, out n)) return n;
            }
            return def;
        }

        public static VcrdbSettings FromConfigString(string txt)
        {
            VcrdbSettings s = new VcrdbSettings();
            Dictionary<string, string> d = ParseKV(txt);
            s.Color = Color.FromArgb(255, Color.FromArgb(GetInt(d, "Color", s.Color.ToArgb())));

            s.Opacity = Clamp(GetInt(d, "Opacity", 255), 0, 255);
            s.OutlineShow = GetInt(d, "OutlineShow", 1) == 1;
            s.OutlineThick = Clamp(GetInt(d, "OutlineThick", 1), 1, 6);
            s.DotShow = GetInt(d, "DotShow", 0) == 1;
            s.DotThick = Clamp(GetInt(d, "DotThick", 2), 1, 24);
            s.InShow = GetInt(d, "InShow", 1) == 1;
            s.InLen = Clamp(GetInt(d, "InLen", 6), 0, 30);
            s.InThick = Clamp(GetInt(d, "InThick", 2), 1, 12);
            s.InOff = Clamp(GetInt(d, "InOff", 3), 0, 30);
            s.OutShow = GetInt(d, "OutShow", 0) == 1;
            s.OutLen = Clamp(GetInt(d, "OutLen", 2), 0, 30);
            s.OutThick = Clamp(GetInt(d, "OutThick", 2), 1, 12);
            s.OutOff = Clamp(GetInt(d, "OutOff", 10), 0, 60);
            s.OffsetX = Clamp(GetInt(d, "OffsetX", 0), -300, 300);
            s.OffsetY = Clamp(GetInt(d, "OffsetY", 0), -300, 300);
            s.Scale = Clamp(GetInt(d, "Scale", 100), 50, 300);
            s.TShape = GetInt(d, "TShape", 0) == 1;
            s.Pulse = GetInt(d, "Pulse", 0) == 1;
            s.Marker = (CenterShape)Clamp(GetInt(d, "Marker", 0), 0, 2);
            s.RoundedArms = GetInt(d, "RoundedArms", 0) == 1;
            s.DoubleOutline = GetInt(d, "DoubleOutline", 0) == 1;
            s.TopLength = Clamp(GetInt(d, "TopLength", 100), 0, 200);
            s.RightLength = Clamp(GetInt(d, "RightLength", 100), 0, 200);
            s.BottomLength = Clamp(GetInt(d, "BottomLength", 100), 0, 200);
            s.LeftLength = Clamp(GetInt(d, "LeftLength", 100), 0, 200);
            return s;
        }

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        public string ToShareCode()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(ToConfigString());
            return "VCRDB-" + Convert.ToBase64String(bytes);
        }

        public static bool TryFromShareCode(string code, out VcrdbSettings result)
        {
            result = null;
            if (String.IsNullOrWhiteSpace(code) || code.Length > 2048) return false;
            code = code.Trim();
            if (code.StartsWith("VCRDB-", StringComparison.Ordinal)) code = code.Substring(6);
            try
            {
                string txt = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(code));
                Dictionary<string, string> values = ParseKV(txt);
                VcrdbSettings parsed = FromConfigString(txt);
                // Compare every decoded value against its normalized representation.
                foreach (var setting in ParseKV(parsed.ToConfigString()))
                {
                    int value;
                    string raw;
                    if (!values.TryGetValue(setting.Key, out raw) && ShapeFields.Contains(setting.Key)) continue;
                    if (!Int32.TryParse(raw, out value)
                        || value != Int32.Parse(setting.Value)) return false;
                }
                result = parsed;
                return true;
            }
            catch (FormatException) { return false; }
            catch (DecoderFallbackException) { return false; }
        }
    }

    // ============================================================
    //  ORTAK CROSSHAIR ÇİZİCİ
    // ============================================================
    public static class CrosshairRenderer
    {
        // Geriye dönük uyumlu sarmalayıcı (tam sayı merkez).
        public static void Render(Graphics g, int cx, int cy, VcrdbSettings s, float extraScale)
        {
            Render(g, (double)cx, (double)cy, s, extraScale);
        }

        // ASIL ÇİZİCİ — merkez ONDALIKLI verilir (cxf = Width/2.0 + offset).
        //
        // Neden ondalıklı? Çift genişlikli ekranda (1920, 2560, 3840 ...) gerçek
        // merkez piksel SINIRINDADIR (1920 -> x=960.0). Tam sayı Width/2 ile tek
        // kalınlıklı çizgi 960. piksele oturur ve merkez çizgisinin SAĞINDA kalır
        // -> "hafif sağa kayık". Tek genişlikte ise Width/2 küsuratı atar.
        //
        // Çözüm: her şey gerçek merkez (cxf,cyf) etrafında YANSIMA ile çizilir:
        //   - sağ kol = sol kolun aynası, alt kol = üst kolun aynası (Kx-x-w / Ky-y-h),
        //   - her çizginin kalınlık bandı ekran paritesine göre hizalanır (SymBand),
        // böylece HER çözünürlükte piksel-mükemmel ortalanır. Bant simetrisi için
        // gerekirse kalınlık 1px artırılır (gözle fark edilmez).
        public static void Render(Graphics g, double cxf, double cyf, VcrdbSettings s, float extraScale, int opacity = -1)
        {
            g.SmoothingMode = SmoothingMode.None;
            float sc = extraScale * (s.Scale / 100f);
            if (sc <= 0) sc = 0.01f;

            if (opacity < 0) opacity = s.Opacity;

            int ot = Math.Max(1, (int)Math.Round(s.OutlineThick * sc));
            int dotT = Math.Max(1, (int)Math.Round(s.DotThick * sc));
            int inL = (int)Math.Round(s.InLen * sc);
            int inT = Math.Max(1, (int)Math.Round(s.InThick * sc));
            int inO = (int)Math.Round(s.InOff * sc);
            int outL = (int)Math.Round(s.OutLen * sc);
            int outT = Math.Max(1, (int)Math.Round(s.OutThick * sc));
            int outO = (int)Math.Round(s.OutOff * sc);

            // Yansıma sabitleri: piksel p, (K-1-p) pikseline yansır; 2*cxf tam sayıdır.
            int Kx = (int)Math.Round(cxf * 2.0);
            int Ky = (int)Math.Round(cyf * 2.0);

            // Önce OUTLINE (siyah, genişletilmiş) sonra FILL — fill üstte kalır.
            using (var mainBrush = new SolidBrush(Color.FromArgb(opacity, s.Color)))
            using (var outlineBrush = s.OutlineShow ? new SolidBrush(Color.FromArgb(opacity, 0, 0, 0)) : null)
            using (var halo = s.OutlineShow && s.DoubleOutline ? new SolidBrush(Color.FromArgb(opacity, 255, 255, 255)) : null)
            for (int pass = halo != null ? -1 : 0; pass < 2; pass++)
            {
                if (pass == 0 && !s.OutlineShow) continue;
                Brush b = pass < 0 ? halo : pass == 0 ? outlineBrush : mainBrush;
                int ex = pass < 0 ? ot + Math.Max(1, (int)Math.Round(sc)) : pass == 0 ? ot : 0;   // outline genişlemesi

                if (s.DotShow)
                {
                    int tdx = s.Marker == CenterShape.Ring ? Math.Max(5, dotT) : dotT, tdy = tdx;
                    int x0 = SymBand(Kx, ref tdx);
                    int y0 = SymBand(Ky, ref tdy);
                    Marker(g, b, x0, y0, tdx, tdy, ex, s.Marker);
                }
                if (s.InShow) Arms(g, b, cxf, cyf, Kx, Ky, inT, inL, inO, s, ex);
                if (s.OutShow) Arms(g, b, cxf, cyf, Kx, Ky, outT, outL, outO, s, ex);
            }
        }

        // Keep the temporary alpha layer local to the reticle. The halo must be
        // composited with the fill before opacity is applied, just like UpdateLayeredWindow.
        internal static int Radius(VcrdbSettings s, float scale)
        {
            int extent = s.DotShow ? Math.Max(5, s.DotThick) : 0;
            int armScale = Math.Max(Math.Max(s.TopLength, s.BottomLength), Math.Max(s.LeftLength, s.RightLength));
            if (s.InShow) extent = Math.Max(extent, (s.InLen * armScale + 99) / 100 + s.InOff + s.InThick);
            if (s.OutShow) extent = Math.Max(extent, (s.OutLen * armScale + 99) / 100 + s.OutOff + s.OutThick);
            if (s.OutlineShow) extent += s.OutlineThick + (s.DoubleOutline ? 1 : 0);
            return Math.Max(2, (int)Math.Ceiling(extent * s.Scale / 100.0 * scale) + 3);
        }

        internal static Rectangle PreviewBounds(Rectangle bounds, double x, double y, VcrdbSettings s, float scale)
        {
            int r = Radius(s, scale) + 2;
            return Rectangle.Intersect(bounds, new Rectangle((int)Math.Floor(x)-r, (int)Math.Floor(y)-r, r*2+1, r*2+1));
        }

        internal static void RenderPreview(Graphics g, Rectangle bounds, double x, double y, VcrdbSettings settings,
            float scale, PreviewBuffer buffer = null)
        {
            if (settings.Opacity == 0 || (!settings.DotShow && !settings.HasVisibleArms)) return;
            if (settings.Opacity == 255) { Render(g, x, y, settings, scale, 255); return; }
            var area = PreviewBounds(bounds, x, y, settings, scale);
            if (area.Width <= 0 || area.Height <= 0) return;
            if (buffer != null) buffer.Draw(g, area, x, y, settings, scale);
            else using (var temp = new PreviewBuffer()) temp.Draw(g, area, x, y, settings, scale);
        }

        private static void Marker(Graphics g, Brush brush, int x, int y, int width, int height, int ex, CenterShape shape)
        {
            if (shape == CenterShape.Square)
            {
                g.FillRectangle(brush, x - ex, y - ex, width + ex * 2, height + ex * 2);
                return;
            }

            var mode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (shape == CenterShape.Diamond)
            {
                float cx = x + width / 2f, cy = y + height / 2f;
                g.FillPolygon(brush, new[]
                {
                    new PointF(cx, y - ex), new PointF(x + width + ex, cy),
                    new PointF(cx, y + height + ex), new PointF(x - ex, cy)
                });
            }
            else
            {
                int rim = Math.Min((Math.Min(width, height) - 1) / 2, Math.Max(1, Math.Min(width, height) / 5) + ex);
                using (var path = new GraphicsPath(FillMode.Alternate))
                {
                    path.AddEllipse(x - ex, y - ex, width + ex * 2, height + ex * 2);
                    if (width > rim * 2 && height > rim * 2)
                        path.AddEllipse(x + rim, y + rim, width - rim * 2, height - rim * 2);
                    g.FillPath(brush, path);
                }
            }
            g.SmoothingMode = mode;
        }

        private static void Arms(Graphics g, Brush brush, double cx, double cy, int kx, int ky,
                                 int thickness, int length, int gap, VcrdbSettings settings, int outline)
        {
            if (length <= 0) return;
            int width = thickness, height = thickness;
            int x = SymBand(kx, ref width);
            int y = SymBand(ky, ref height);
            int top = (int)Math.Round(cy - gap - length) + length;
            int left = (int)Math.Round(cx - gap - length) + length;
            int topLength = settings.TShape ? 0 : ScaleArm(length, settings.TopLength);
            int bottomLength = ScaleArm(length, settings.BottomLength);
            int leftLength = ScaleArm(length, settings.LeftLength);
            int rightLength = ScaleArm(length, settings.RightLength);

            FillArm(g, brush, x, top - topLength, width, topLength, outline, settings.RoundedArms);
            FillArm(g, brush, x, ky - top, width, bottomLength, outline, settings.RoundedArms);
            FillArm(g, brush, left - leftLength, y, leftLength, height, outline, settings.RoundedArms);
            FillArm(g, brush, kx - left, y, rightLength, height, outline, settings.RoundedArms);
        }

        private static int ScaleArm(int length, int percent)
        {
            return percent == 0 ? 0 : Math.Max(1, (int)Math.Round(length * percent / 100.0));
        }

        // [start, start+t-1] bandını, X=K/2 (gerçek merkez) etrafında SİMETRİK yapar.
        // K-t tek ise (parite uyuşmazsa) kalınlığı 1 artırır ki bant tam ortalansın.
        private static int SymBand(int K, ref int t)
        {
            if (((K - t) & 1) != 0) t++;
            return (K - t) / 2;
        }

        private static void FillArm(Graphics g, Brush brush, int x, int y, int width, int height, int ex, bool rounded)
        {
            if (width <= 0 || height <= 0) return;
            var bounds = new Rectangle(x - ex, y - ex, width + ex * 2, height + ex * 2);
            int radius = Math.Min(bounds.Width, bounds.Height) / 2;
            if (!rounded || radius == 0)
            {
                g.FillRectangle(brush, bounds);
                return;
            }

            var mode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Draw.RoundRect(bounds.X, bounds.Y, bounds.Width, bounds.Height, radius))
                g.FillPath(brush, path);
            g.SmoothingMode = mode;
        }
    }

    internal sealed class PreviewBuffer : IDisposable
    {
        private Bitmap pixels;
        private System.Drawing.Imaging.ImageAttributes attributes;
        private int opacity;

        internal void Draw(Graphics g, Rectangle area, double x, double y, VcrdbSettings settings, float scale)
        {
            // Round up so neighboring pulse frames share an allocation.
            if (pixels == null || pixels.Width < area.Width || pixels.Height < area.Height ||
                pixels.Width > area.Width * 2 + 32 || pixels.Height > area.Height * 2 + 32)
            {
                if (pixels != null) pixels.Dispose();
                pixels = new Bitmap((area.Width + 31) & ~31, (area.Height + 31) & ~31,
                    System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            }
            if (attributes == null || opacity != settings.Opacity)
            {
                if (attributes == null) attributes = new System.Drawing.Imaging.ImageAttributes();
                opacity = settings.Opacity;
                attributes.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = opacity / 255f });
            }
            using (var canvas = Graphics.FromImage(pixels))
            {
                canvas.Clear(Color.Transparent);
                // Translate the canvas, not the input, to preserve half-pixel rounding.
                canvas.TranslateTransform(-area.Left, -area.Top);
                CrosshairRenderer.Render(canvas, x, y, settings, scale, 255);
            }
            g.DrawImage(pixels, area, 0, 0, area.Width, area.Height, GraphicsUnit.Pixel, attributes);
        }

        public void Dispose()
        {
            if (pixels != null) { pixels.Dispose(); pixels = null; }
            if (attributes != null) { attributes.Dispose(); attributes = null; }
        }
    }

    // ============================================================
    //  KALICILIK
    // ============================================================
    public class AppConfig
    {
        public VcrdbSettings Settings;
        public AccentTheme Accent;
        public GlassMaterial Material;
        internal bool EnglishUi;
        public bool HkCtrl, HkAlt, HkShift;
        public Keys HkKey;
        public string MonitorDevice = "";
        public bool BackgroundPulse;
        internal int AnimationFps = 30;
        internal bool ReduceMotion;
        public bool HoldVisibility;
        internal readonly ProfileLibrary Library = new ProfileLibrary();
        public readonly Dictionary<string, string> GameProfiles =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        internal string ProfileForGame(string executable)
        {
            string profile;
            return executable != null && GameProfiles.TryGetValue(executable, out profile) ? profile : null;
        }

        public AppConfig()
        {
            Settings = new VcrdbSettings();
            Accent = AccentTheme.Burgundy;
            HkCtrl = true; HkAlt = true; HkShift = false;
            HkKey = Keys.C;

        }
    }

    public static class ConfigManager
    {
        public static string Dir;
        public static string ConfigPath;
        public static string ProfilesDir;

        static ConfigManager()
        {
            Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VCRDBCrosshair");
            ConfigPath = Path.Combine(Dir, "config.ini");
            ProfilesDir = Path.Combine(Dir, "profiles");
            try
            {
                if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir);
                if (!Directory.Exists(ProfilesDir)) Directory.CreateDirectory(ProfilesDir);
            }
            catch { }
        }

        public static AppConfig Load()
        {
            AppConfig c = new AppConfig();
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string txt = ReadSettings(ConfigPath, 512 * 1024);
                    c.Settings = VcrdbSettings.FromConfigString(txt);
                    Dictionary<string, string> d = VcrdbSettings.ParseKV(txt);
                    int accent = VcrdbSettings.GetInt(d, "Accent", (int)c.Accent);
                    if (Enum.IsDefined(typeof(AccentTheme), accent)) c.Accent = (AccentTheme)accent;
                    c.HkCtrl = VcrdbSettings.GetInt(d, "HkCtrl", 1) == 1;
                    c.HkAlt = VcrdbSettings.GetInt(d, "HkAlt", 1) == 1;
                    c.HkShift = VcrdbSettings.GetInt(d, "HkShift", 0) == 1;
                    int key = VcrdbSettings.GetInt(d, "HkKey", (int)Keys.C);
                    if (HotkeyBox.IsSupportedKey((Keys)key)) c.HkKey = (Keys)key;
                    else { c.HkCtrl = true; c.HkAlt = true; c.HkShift = false; }
                    d.TryGetValue("MonitorDevice", out c.MonitorDevice);
                    int fps = VcrdbSettings.GetInt(d, "AnimationFps", 30);
                    c.AnimationFps = fps == 15 || fps == 60 ? fps : 30;
                    c.ReduceMotion = VcrdbSettings.GetInt(d, "ReduceMotion", 0) == 1;
                    c.BackgroundPulse = VcrdbSettings.GetInt(d, "BackgroundPulse", 0) == 1;
                    c.HoldVisibility = VcrdbSettings.GetInt(d, "HoldVisibility", 0) == 1;
                    c.EnglishUi = VcrdbSettings.GetInt(d, "EnglishUi", 0) == 1;
                    c.Library.Load(d);
                    int material = VcrdbSettings.GetInt(d, "Material", 0);
                    foreach (var item in d)
                    {
                        if (!item.Key.StartsWith("Game.", StringComparison.Ordinal)) continue;
                        string executable = item.Key.Substring(5);
                        if (GameProfileWatcher.IsExecutableName(executable) && ConfigManager.IsValidProfileName(item.Value))
                            c.GameProfiles[executable] = item.Value;
                    }
                    if (Enum.IsDefined(typeof(GlassMaterial), material)) c.Material = (GlassMaterial)material;
                    if (!d.ContainsKey("Material") && c.Accent == AccentTheme.Orange) c.Accent = AccentTheme.Burgundy;
                }
            }
            catch { }
            return c;
        }

        public static bool Save(AppConfig c)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(c.Settings.ToConfigString());
                sb.AppendLine("Accent=" + (int)c.Accent);
                sb.AppendLine("HkCtrl=" + (c.HkCtrl ? 1 : 0));
                sb.AppendLine("HkAlt=" + (c.HkAlt ? 1 : 0));
                sb.AppendLine("HkShift=" + (c.HkShift ? 1 : 0));
                sb.AppendLine("HkKey=" + (int)c.HkKey);
                sb.AppendLine("MonitorDevice=" + c.MonitorDevice);
                sb.AppendLine("AnimationFps=" + c.AnimationFps);
                sb.AppendLine("ReduceMotion=" + (c.ReduceMotion ? 1 : 0));
                sb.AppendLine("BackgroundPulse=" + (c.BackgroundPulse ? 1 : 0));
                sb.AppendLine("HoldVisibility=" + (c.HoldVisibility ? 1 : 0));
                sb.AppendLine("EnglishUi=" + (c.EnglishUi ? 1 : 0));
                c.Library.Append(sb);
                sb.AppendLine("Material=" + (int)c.Material);
                foreach (var item in c.GameProfiles) sb.AppendLine("Game." + item.Key + "=" + item.Value);
                Directory.CreateDirectory(Dir);
                WriteAtomically(ConfigPath, sb.ToString());
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        internal static void WriteAtomically(string path, string content, bool replace = true)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, content, new UTF8Encoding(false));
                if (replace && File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { File.Delete(temporary); }
        }

        public static List<string> ListProfiles()
        {
            List<string> list = new List<string>();
            try
            {
                if (Directory.Exists(ProfilesDir))
                {
                    string[] files = Directory.GetFiles(ProfilesDir, "*.txt");
                    foreach (string f in files) list.Add(Path.GetFileNameWithoutExtension(f));
                    list.Sort(StringComparer.CurrentCultureIgnoreCase);
                }
            }
            catch { }
            return list;
        }

        public static bool IsValidProfileName(string name)
        {
            if (String.IsNullOrWhiteSpace(name) || name.Length > 40 || name.EndsWith(".")
                || name.EndsWith(" ") || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return false;
            string stem = name.Split('.')[0].TrimEnd();
            return !System.Text.RegularExpressions.Regex.IsMatch(stem,
                "^(CON|PRN|AUX|NUL|CONIN\\$|CONOUT\\$|COM[0-9¹²³]|LPT[0-9¹²³])$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        }

        public static bool ProfileExists(string name)
        {
            return IsValidProfileName(name) && File.Exists(Path.Combine(ProfilesDir, name + ".txt"));
        }

        public static void SaveProfile(string name, VcrdbSettings s)
        {
            if (!IsValidProfileName(name)) throw new ArgumentException("Invalid profile name.");
            Directory.CreateDirectory(ProfilesDir);
            WriteAtomically(Path.Combine(ProfilesDir, name + ".txt"), s.ToConfigString());
        }

        internal static bool TryAddProfile(string name, VcrdbSettings settings)
        {
            if (!IsValidProfileName(name)) throw new ArgumentException("Invalid profile name.");
            Directory.CreateDirectory(ProfilesDir);
            string path = Path.Combine(ProfilesDir, name + ".txt");
            if (File.Exists(path)) return false;
            try { WriteAtomically(path, settings.ToConfigString(), false); }
            catch (IOException)
            {
                if (File.Exists(path)) return false;
                throw;
            }
            return true;
        }

        public static VcrdbSettings LoadProfile(string name)
        {
            if (!ProfileExists(name)) return null;
            try { return VcrdbSettings.FromConfigString(ReadSettings(Path.Combine(ProfilesDir, name + ".txt"))); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public static void DeleteProfile(string name)
        {
            if (!IsValidProfileName(name)) throw new ArgumentException("Invalid profile name.");
            File.Delete(Path.Combine(ProfilesDir, name + ".txt"));
        }

        private static string ReadSettings(string path, int maxBytes = 8192)
        {
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length > maxBytes) throw new IOException("Settings file is too large.");
                using (var reader = new StreamReader(stream)) return reader.ReadToEnd();
            }
        }
    }

    // ============================================================
    //  TOGGLE SWITCH
    // ============================================================
    public class ToggleSwitch : GlassControl
    {
        private bool _checked = false;
        private float anim = 0f;
        private System.Windows.Forms.Timer timer;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    StartAnim();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value;
            anim = value ? 1f : 0f;
            timer.Stop();
            Invalidate();
        }

        public ToggleSwitch()
        {
            AccessibleRole = AccessibleRole.CheckButton;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            this.Size = new Size(48, 30);
            this.Cursor = Cursors.Hand;
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 15;
            timer.Tick += new EventHandler(OnTick);
            anim = _checked ? 1f : 0f;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }

        private void StartAnim()
        {
            if (!Anim.AnimateUi || !Visible) { SetCheckedSilent(_checked); return; }
            if (!timer.Enabled) timer.Start();
        }

        private void OnTick(object s, EventArgs e)
        {
            float target = _checked ? 1f : 0f;
            anim = anim + (target - anim) * 0.35f;
            if (Math.Abs(target - anim) < 0.01f) { anim = target; timer.Stop(); }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { Checked = !_checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = this.Width;
            int h = this.Height;
            int trackH = 22;
            int trackY = (h - trackH) / 2;
            Color track = Anim.LerpColor(Theme.Track, Theme.Accent, anim);
            using (SolidBrush tb = new SolidBrush(track))
            using (GraphicsPath p = Draw.RoundRect(0, trackY, w, trackH, trackH / 2))
                g.FillPath(tb, p);

            int knob = 16;
            int travel = w - knob - 6;
            int kx = 3 + (int)(travel * anim);
            int ky = (h - knob) / 2;
            using (SolidBrush kb = new SolidBrush(Anim.LerpColor(Theme.Text, Theme.Bg, anim)))
                g.FillEllipse(kb, kx, ky, knob, knob);
            base.OnPaint(e);
        }
    }

    // ============================================================
    //  MODERN SLIDER
    // ============================================================
    public class ModernSlider : GlassControl
    {
        private int _value = 50;
        private int _min = 0;
        private int _max = 100;
        private bool isDragging = false;
        private TextBox input;
        private bool hovered = false;
        private float thumbAnim = 0f;
        private System.Windows.Forms.Timer timer;
        public bool ShowValue = true;
        public string Suffix = "";
        public event EventHandler ValueChanged;

        public int Minimum { get { return _min; } set { _min = value; Invalidate(); } }
        public int Maximum { get { return _max; } set { _max = value; Invalidate(); } }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(_min, Math.Min(_max, value));
                if (_value != v) { _value = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
            }
        }

        public void SetValueSilent(int value)
        {
            int v = Math.Max(_min, Math.Min(_max, value));
            _value = v; Invalidate();
        }

        public ModernSlider()
        {
            AccessibleRole = AccessibleRole.Slider;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            this.Size = new Size(220, 28);
            this.Cursor = Cursors.Hand;
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 15;
            timer.Tick += new EventHandler(OnTick);
        }

        private int TrackLeft() { return 8; }
        private int TrackRight() { return ShowValue ? Width - 75 : Width - 8; }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }

        private void StartAnim()
        {
            if (!Anim.AnimateUi || !Visible)
            {
                timer.Stop();
                thumbAnim = hovered || isDragging ? 1f : 0f;
                Invalidate();
            }
            else if (!timer.Enabled) timer.Start();
        }

        private void OnTick(object s, EventArgs e)
        {
            float target = (hovered || isDragging) ? 1f : 0f;
            thumbAnim = thumbAnim + (target - thumbAnim) * 0.3f;
            if (Math.Abs(target - thumbAnim) < 0.01f) { thumbAnim = target; timer.Stop(); }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; StartAnim(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; StartAnim(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (ShowValue && e.X >= Width - 60) { EditValue(); return; }
            Capture = true;
            isDragging = true;
            StartAnim();
            UpdateValueFromMouse(e.X);
        }

        internal bool Editing { get { return input != null && input.Visible; } }

        private void EditValue()
        {
            if (input == null)
            {
                input = new TextBox
                {
                    BackColor = Theme.BgPanelAlt, ForeColor = Theme.Text, Font = Font,
                    TextAlign = HorizontalAlignment.Center, BorderStyle = BorderStyle.None,
                    AccessibleName = AccessibleName, MaxLength = 5, TabStop = false
                };
                input.KeyDown += delegate(object sender, KeyEventArgs key)
                {
                    if (key.KeyCode != Keys.Enter && key.KeyCode != Keys.Escape) return;
                    key.SuppressKeyPress = true;
                    if (key.KeyCode == Keys.Escape) input.Text = Value.ToString();
                    Focus();
                };
                input.Leave += delegate
                {
                    int value;
                    if (Int32.TryParse(input.Text, out value)) Value = value;
                    input.Hide();
                    Invalidate();
                };
                Controls.Add(input);
            }
            input.Text = Value.ToString();
            input.SetBounds(Width - 55, (Height - input.Height) / 2, 49, input.Height);
            input.Show();
            Invalidate();
            input.Focus();
            input.SelectAll();
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (isDragging) UpdateValueFromMouse(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Capture = false; base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture) { isDragging = false; StartAnim(); }
            base.OnMouseCaptureChanged(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down
                || keyData == Keys.Home || keyData == Keys.End || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && ShowValue) { EditValue(); e.SuppressKeyPress = true; return; }
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value--;
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value++;
            else if (e.KeyCode == Keys.Home) Value = Minimum;
            else if (e.KeyCode == Keys.End) Value = Maximum;
            else { base.OnKeyDown(e); return; }
            e.Handled = true;
        }

        private void UpdateValueFromMouse(int x)
        {
            int tl = TrackLeft();
            int tr = TrackRight();
            if (tr <= tl) return;
            float pct = (float)(x - tl) / (tr - tl);
            pct = Math.Max(0, Math.Min(1, pct));
            Value = _min + (int)Math.Round(pct * (_max - _min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int tl = TrackLeft();
            int tr = TrackRight();
            int trackH = 4;
            int trackY = (this.Height - trackH) / 2;
            float pct = _max == _min ? 0 : (float)(_value - _min) / (_max - _min);
            int fillW = (int)((tr - tl) * pct);

            using (SolidBrush bg = new SolidBrush(Theme.Track))
            using (GraphicsPath p = Draw.RoundRect(tl, trackY, tr - tl, trackH, trackH / 2))
                g.FillPath(bg, p);

            if (fillW > 0)
                using (SolidBrush fb = new SolidBrush(Enabled ? Theme.AccentInk : Theme.Track))
                using (GraphicsPath p = Draw.RoundRect(tl, trackY, fillW, trackH, trackH / 2))
                    g.FillPath(fb, p);

            int baseR = 12;
            int r = baseR + (int)(4 * thumbAnim);
            int thumbX = tl + fillW - r / 2;
            int thumbY = (this.Height - r) / 2;
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(60, Theme.Accent)))
                g.FillEllipse(glow, thumbX - 3, thumbY - 3, r + 6, r + 6);
            using (SolidBrush tb = new SolidBrush(Color.White))
                g.FillEllipse(tb, thumbX, thumbY, r, r);
            using (Pen pen = new Pen(Theme.Accent, 2f))
                g.DrawEllipse(pen, thumbX, thumbY, r, r);

            if (ShowValue)
            {
                string txt = _value.ToString() + Suffix;
                Rectangle vr = new Rectangle(Width - 60, 1, 59, Height - 2);
                if (Editing)
                {
                    using (var shape = Draw.RoundRect(vr.X, vr.Y, vr.Width - 1, vr.Height - 1, 6))
                    using (var brush = new SolidBrush(Theme.BgPanelAlt))
                    using (var pen = new Pen(Theme.Accent, 1.6f))
                    {
                        g.FillPath(brush, shape);
                        g.DrawPath(pen, shape);
                    }
                }
                else Glass.Card(g, vr, 6, Theme.BgPanelAlt, isDragging);
                if (!Editing) TextRenderer.DrawText(g, txt, Font, vr, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            base.OnPaint(e);
        }
    }

    // ============================================================
    //  MODERN BUTON
    // ============================================================
    public class ModernButton : GlassControl
    {
        private bool hovered = false;
        private bool pressed = false;
        internal string Glyph;
        internal Color Sample;
        public bool Ghost = false;
        public int CornerRadius = 10;
        protected override int FocusRadius { get { return Glass.Material == GlassMaterial.Technical ? Math.Min(CornerRadius, 5) : CornerRadius; } }

        public ModernButton()
        {
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            this.Size = new Size(150, 40);
            this.Font = Theme.ButtonFont;
            this.Cursor = Cursors.Hand;
        }

        private bool selected;
        public bool Selected
        {
            get { return selected; }
            set { selected = value; ResetTheme(); }
        }

        internal bool Segment;
        private float heat, from;
        private int started;
        private static readonly List<ModernButton> transitions = new List<ModernButton>();
        private static readonly Timer fade = new Timer { Interval = 16 };

        static ModernButton()
        {
            fade.Tick += delegate
            {
                int now = Environment.TickCount;
                for (int i = transitions.Count - 1; i >= 0; i--)
                {
                    var item = transitions[i];
                    float t = !item.Visible || !Anim.AnimateUi ? 1f : Math.Min(1f, unchecked(now - item.started) / 180f);
                    float target = item.hovered ? 1f : 0f;
                    item.heat = target + (item.from - target) * (1f-t) * (1f-t);
                    if (t >= 1f) transitions.RemoveAt(i);
                    item.Invalidate();
                }
                if (transitions.Count == 0) fade.Stop();
            };
        }

        private void SetHover(bool value)
        {
            hovered = value && Enabled;
            if (!hovered) pressed = false;
            if (Anim.AnimateUi && Visible)
            {
                from = heat;
                started = Environment.TickCount;
                if (!transitions.Contains(this)) transitions.Add(this);
                fade.Start();
            }
            else
            {
                heat = hovered ? 1f : 0f;
                EndTransition();
            }
            Invalidate();
        }

        private void EndTransition()
        {
            if (transitions.Remove(this) && transitions.Count == 0) fade.Stop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) EndTransition();
            base.Dispose(disposing);
        }

        public void ResetTheme() { Invalidate(); }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled) { pressed = hovered = false; heat = 0; EndTransition(); }
            Invalidate();
            base.OnEnabledChanged(e);
        }
        protected override void OnVisibleChanged(EventArgs e)
        {
            if (!Visible) { pressed = hovered = false; heat = 0; EndTransition(); }
            base.OnVisibleChanged(e);
        }
        protected override void OnMouseEnter(EventArgs e) { SetHover(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { SetHover(false); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = e.Button == MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && pressed) { pressed = false; Invalidate(); }
            base.OnMouseCaptureChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool primary = !Ghost && Enabled;
            int shift = pressed ? 1 : primary && heat > .55f && Anim.AnimateUi ? -1 : 0;
            var frame = ClientRectangle;
            if (Segment)
                Glass.Segment(g, frame, Selected, pressed ? 1f : heat);
            else
            {
                if (primary) { frame.Inflate(0, -1); frame.Offset(0, shift); }
                Glass.Button(g, frame, FocusRadius, primary, Selected, heat, pressed, Enabled, Name);
            }

            Color ink = !Enabled ? Anim.LerpColor(Theme.BgPanel, Theme.TextDim, .61f)
                : primary ? Color.FromArgb(36, 18, 28)
                : Selected ? Theme.Text : Anim.LerpColor(Color.FromArgb(234, 212, 222), Color.White, heat);
            const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            int textWidth = Text.Length == 0 ? 0 : TextRenderer.MeasureText(g, Text, Font,
                new Size(Int32.MaxValue, Int32.MaxValue), flags).Width;
            int icon = !Sample.IsEmpty ? 14 : Glyph != null ? 18 : 0;
            int gap = icon == 0 || textWidth == 0 ? 0 : 8;
            if (textWidth + icon + gap > Width - 10 && icon > 0) gap = 4;
            if (textWidth + icon + gap > Width - 8 && icon > 0 && Sample.IsEmpty) icon = gap = 0;
            int x = Math.Max(4, (Width - textWidth - icon - gap) / 2);
            int y = Height / 2 + shift;
            if (!Sample.IsEmpty)
            {
                using (var brush = new SolidBrush(Sample)) g.FillEllipse(brush, x, y-7, 14, 14);
                if (Selected) Draw.DrawGlyph(g, "check", new Rectangle(x-2, y-9, 18, 18), Theme.Bg);
            }
            else if (icon > 0)
            {
                Color glyphInk = !Enabled || primary || Glyph == "eye-off" ? ink : Anim.LerpColor(Theme.AccentInk, Color.White, heat);
                Draw.DrawGlyph(g, Glyph, new Rectangle(x, y-9, 18, 18), glyphInk);
            }
            if (textWidth > 0)
            {
                int start = x + icon + gap;
                TextRenderer.DrawText(g, Text, Font, new Rectangle(start, shift, Width - 4 - start, Height),
                    ink, flags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            base.OnPaint(e);
        }
    }

    // ============================================================
    //  NAV ITEM (kenar menü öğesi)
    // ============================================================
    public class NavItem : GlassControl
    {
        private bool hovered = false;
        private bool selected = false;
        private string glyph;
        public int PageIndex;

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        public NavItem(string text, string glyphKey, int pageIndex)
        {
            AccessibleRole = AccessibleRole.PageTab;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            this.Text = text;
            this.glyph = glyphKey;
            this.PageIndex = pageIndex;
            this.Size = new Size(160, 42);
            this.Cursor = Cursors.Hand;
            this.Font = Theme.NavFont;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (selected || hovered)
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool rose = Theme.Current == AccentTheme.Burgundy;
                Color tint = selected && rose ? Color.FromArgb(172, 66, 101) : Theme.Accent;
                using (var shape = Draw.RoundRect(0, 1, Width-1, Height-3, 10))
                using (var fill = new SolidBrush(Color.FromArgb(selected ? (rose ? 62 : 34) : 21, tint)))
                using (var edge = new Pen(Color.FromArgb(50, Theme.Accent)))
                {
                    g.FillPath(fill, shape);
                    if (selected) g.DrawPath(edge, shape);
                }
            }
            Color iconColor = selected ? Theme.Accent : Theme.TextDim;
            Color textColor = selected ? Theme.Text : hovered ? Theme.AccentInk : Theme.TextDim;
            Rectangle ir = new Rectangle(14, (this.Height - 18) / 2, 18, 18);
            Draw.DrawGlyph(g, glyph, ir, iconColor);

            Rectangle tr = new Rectangle(44, 0, this.Width - 48, this.Height);
            TextRenderer.DrawText(g, this.Text, this.Font, tr, textColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            base.OnPaint(e);
        }
    }

    // ============================================================
    //  TAB STRIP
    // ============================================================
    public class TabStrip : GlassControl
    {
        private string[] tabs;
        private int selected = 0;
        private int hoverIndex = -1;
        private int[] starts;
        private int[] widths;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex { get { return selected; } }
        internal string SelectedTitle { get { return tabs[selected]; } }

        public TabStrip(string[] tabs)
        {
            AccessibleRole = AccessibleRole.PageTabList;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            this.tabs = tabs;
            this.Size = new Size(500, 42);
            this.Font = Theme.ButtonFont;
            this.Cursor = Cursors.Hand;
            AccessibleName = UiText.Get("Nişangâh bileşenleri");
            AccessibleDescription = tabs[0];
            starts = new int[tabs.Length];
            widths = new int[tabs.Length];
            Resize += delegate { LayoutTabs(); };
            LayoutTabs();
        }

        private void LayoutTabs()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                starts[i] = Width * i / tabs.Length;
                widths[i] = Width * (i + 1) / tabs.Length - starts[i];
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = HitTest(e.X);
            if (idx != hoverIndex) { hoverIndex = idx; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { hoverIndex = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) SelectTab(HitTest(e.X));
            base.OnMouseClick(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right)
            {
                int delta = e.KeyCode == Keys.Left ? -1 : 1;
                SelectTab((selected + delta + tabs.Length) % tabs.Length);
                e.Handled = true;
            }
            else base.OnKeyDown(e);
        }

        private void SelectTab(int index)
        {
            if (index < 0 || index >= tabs.Length || index == selected) return;
            selected = index;
            AccessibleDescription = tabs[index];
            Invalidate();
            if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
        }

        private int HitTest(int x)
        {
            for (int i = 0; i < tabs.Length; i++)
                if (x >= starts[i] && x < starts[i] + widths[i]) return i;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Glass.SegmentTrack(g, ClientRectangle);
            for (int i = 0; i < tabs.Length; i++)
            {
                var tr = new Rectangle(starts[i]+3, 4, widths[i]-6, Height-8);
                Glass.Segment(g, tr, i == selected, i == hoverIndex ? 1f : 0f);
                Color c = i == selected || i == hoverIndex ? Theme.Text : Theme.TextDim;
                TextRenderer.DrawText(g, tabs[i], Font, tr, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            base.OnPaint(e);
        }
    }

    // ============================================================
    //  CANLI ÖNİZLEME
    // ============================================================
    public class PreviewPanel : Control
    {
        private VcrdbSettings settings;
        private Bitmap background;
        private readonly PreviewBuffer alphaBuffer = new PreviewBuffer();
        private int backdropMode = -1;
        private GlassMaterial backdropMaterial;
        private readonly Timer pulseTimer;
        private float phase;
        private int lastTick;
        internal int BgMode { get; private set; }

        internal void SetBackgroundMode(int mode)
        {
            BgMode = mode;
            SyncAnimation();
        }
        public float Zoom = 2f;

        public PreviewPanel(VcrdbSettings s)
        {
            settings = s.Clone();
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Size = new Size(230, 200);
            pulseTimer = new Timer { Interval = Anim.Interval };
            pulseTimer.Tick += delegate
            {
                phase = (float)Anim.NextPhase(phase, ref lastTick);
                if (BgMode == VisibilityScenes.Motion) Invalidate();
                else Invalidate(CrosshairRenderer.PreviewBounds(ClientRectangle, CenterX, CenterY, settings, Zoom * 1.07f));
            };
            VisibleChanged += delegate { SyncAnimation(); };
            AccessibleName = UiText.Get("Canlı nişangâh önizlemesi");
            AccessibleRole = AccessibleRole.Graphic;
        }

        public void SetSettings(VcrdbSettings s)
        {
            settings.CopyFrom(s);
            SyncAnimation();
        }

        internal void SyncAnimation()
        {
            if (Disposing || IsDisposed) return;
            var form = FindForm();
            bool active = Visible && (form == null || form.WindowState != FormWindowState.Minimized);
            if (!pulseTimer.Enabled) lastTick = Environment.TickCount;
            pulseTimer.Interval = Anim.Interval;
            pulseTimer.Enabled = active && (BgMode == VisibilityScenes.Motion ||
                (settings.Pulse && settings.Opacity > 0 && (settings.DotShow || settings.HasVisibleArms)));
            if (!pulseTimer.Enabled) phase = 0;
            if (!active || settings.Opacity == 0 || settings.Opacity == 255 || (!settings.DotShow && !settings.HasVisibleArms)) alphaBuffer.Dispose();
            if (!active && background != null)
            {
                background.Dispose();
                background = null;
            }
            if (active) Invalidate();
        }

        private double CenterX { get { return Width / 2.0 + settings.OffsetX * 0.18 * Zoom; } }
        private double CenterY { get { return Height / 2.0 + settings.OffsetY * 0.18 * Zoom; } }

        private void UpdateBackdrop()
        {
            if (background != null && background.Size == ClientSize && backdropMode == BgMode && (BgMode != 0 || backdropMaterial == Glass.Material)) return;
            if (background != null) background.Dispose();
            background = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            backdropMode = BgMode;
            backdropMaterial = Glass.Material;
            using (var g = Graphics.FromImage(background))
            {
                if (BgMode == NightScene.Mode) NightScene.Paint(g, ClientRectangle);
                else if (BgMode < VisibilityScenes.Sky) Optics.PaintBackdrop(g, ClientRectangle, BgMode);
                else VisibilityScenes.Paint(g, ClientRectangle, BgMode);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 2 || Height < 2) return;
            UpdateBackdrop();
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var state = g.Save();
            using (var shape = Draw.RoundRect(0, 0, Width - 1, Height - 1, 15))
            {
                g.SetClip(shape, CombineMode.Intersect);
                g.DrawImage(background, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
                if (BgMode == VisibilityScenes.Motion) VisibilityScenes.PaintMotion(g, ClientRectangle, phase);
                float scale = settings.Pulse ? (float)(1 + 0.07 * Math.Sin(phase)) : 1;
                CrosshairRenderer.RenderPreview(g, ClientRectangle, CenterX, CenterY, settings, Zoom * scale, alphaBuffer);
                g.Restore(state);
                if (ClientRectangle.Contains(e.ClipRectangle) && e.ClipRectangle.Left > 30 && e.ClipRectangle.Top > 30 &&
                    e.ClipRectangle.Right < Width - 30 && e.ClipRectangle.Bottom < Height - 30) return;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var edge = new LinearGradientBrush(ClientRectangle, Color.FromArgb(183, 137, 149), Theme.Border, 66f))
                using (var pen = new Pen(edge)) g.DrawPath(pen, shape);
            }
            Color tag = BgMode == 2 || BgMode == VisibilityScenes.Sky ? Theme.Bg : Theme.Text;
            using (var pen = new Pen(Color.FromArgb(170,tag), 1.4f))
            {
                for (int i = 0; i < 4; i++)
                {
                    int dx = (i & 1) == 0 ? 1 : -1, dy = i < 2 ? 1 : -1;
                    int x = dx == 1 ? 16 : Width-17, y = dy == 1 ? 16 : Height-17;
                    g.DrawLines(pen, new[] { new Point(x+dx*13,y),new Point(x,y),new Point(x,y+dy*13) });
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                pulseTimer.Dispose();
                alphaBuffer.Dispose();
                if (background != null) { background.Dispose(); background = null; }
            }
            base.Dispose(disposing);
        }
    }


    // ============================================================
    //  PRESET KARTI
    // ============================================================
    public class PresetCard : GlassControl
    {
        private VcrdbSettings preview;
        private string title;
        private static readonly Font CardFont = new Font("Segoe UI Semibold", 12f, GraphicsUnit.Pixel);
        private bool hovered;
        internal VcrdbSettings Design { get { return preview; } }
        public string ProfileName;   // null => yerleşik preset
        public event EventHandler Activated;
        public event EventHandler DeleteRequested;
        public string SecondaryText;

        public PresetCard(string title, VcrdbSettings s, string profileName)
        {
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            this.title = title;
            AccessibleName = title;
            this.preview = s.Clone();
            this.ProfileName = profileName;
            this.Size = new Size(116, 114);
            this.Cursor = Cursors.Hand;
            this.Font = CardFont;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            if (Activated != null) Activated(this, EventArgs.Empty);
            base.OnClick(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && ContextMenuStrip == null && ProfileName != null && DeleteRequested != null)
                DeleteRequested(this, EventArgs.Empty);
            base.OnMouseClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete && ProfileName != null && DeleteRequested != null)
                DeleteRequested(this, EventArgs.Empty);
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = hovered ? Anim.LerpColor(Theme.BgPanel, Theme.Accent, 0.13f) : Theme.BgPanel;
            Glass.Card(g, ClientRectangle, 14, bg, hovered);
            bool hasTags = !String.IsNullOrEmpty(SecondaryText);
            int footer = hasTags ? 40 : 26;
            int room = Math.Min(Width, Height - footer) - 8;
            float zoom = Math.Min(1.9f, room / (2f * CrosshairRenderer.Radius(preview, 1f)));
            var state = g.Save();
            g.SetClip(new Rectangle(4, 4, Width - 8, Height - footer - 5), CombineMode.Intersect);
            CrosshairRenderer.RenderPreview(g, ClientRectangle, Width / 2.0, (Height - footer) / 2.0, preview, zoom);
            g.Restore(state);

            Rectangle tr = new Rectangle(3, Height - footer, Width - 6, 20);
            if (hasTags)
                TextRenderer.DrawText(g, SecondaryText, Font, new Rectangle(3, Height - 18, Width - 6, 16),
                    Theme.TextDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, title, this.Font, tr, hovered ? Theme.Text : Theme.TextDim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            base.OnPaint(e);
        }
    }

    // ============================================================
    //  RENK SPEKTRUMU
    // ============================================================
    public class ColorSpectrumControl : Control
    {
        private Bitmap spectrum;
        public event EventHandler ColorChanged;
        private Color _selectedColor;
        private int markerX = -1, markerY = -1;

        public Color SelectedColor { get { return _selectedColor; } }

        public ColorSpectrumControl()
        {
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            this.Size = new Size(200, 22);
            this.Cursor = Cursors.Cross;
            AccessibleName = UiText.Get("Renk spektrumu");
            TabStop = true;
            _selectedColor = Color.Lime;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            GenerateSpectrum();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && spectrum != null) { spectrum.Dispose(); spectrum = null; }
            base.Dispose(disposing);
        }

        private void GenerateSpectrum()
        {
            if (this.Width == 0 || this.Height == 0) return;
            if (spectrum != null) spectrum.Dispose();
            spectrum = new Bitmap(this.Width, this.Height);
            using (Graphics g = Graphics.FromImage(spectrum))
            {
                Rectangle rect = new Rectangle(0, 0, this.Width, this.Height);
                Color[] colors = { Color.Red, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta, Color.Red };
                float[] positions = { 0.0f, 0.16f, 0.33f, 0.50f, 0.66f, 0.83f, 1.0f };
                ColorBlend blend = new ColorBlend();
                blend.Colors = colors;
                blend.Positions = positions;
                using (LinearGradientBrush b = new LinearGradientBrush(rect, Color.Black, Color.Black, 0f))
                {
                    b.InterpolationColors = blend;
                    g.FillRectangle(b, rect);
                }
                // üst/alt: beyaz->renk->siyah dikey karışım
                using (LinearGradientBrush wb = new LinearGradientBrush(new Rectangle(0, 0, this.Width, this.Height / 2 + 1), Color.FromArgb(180, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillRectangle(wb, 0, 0, this.Width, this.Height / 2);
                using (LinearGradientBrush bb = new LinearGradientBrush(new Rectangle(0, this.Height / 2 - 1, this.Width, this.Height / 2 + 2), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(180, 0, 0, 0), 90f))
                    g.FillRectangle(bb, 0, this.Height / 2, this.Width, this.Height / 2 + 1);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (spectrum != null)
            {
                var state = e.Graphics.Save();
                using (var frame = Draw.RoundRect(0, 0, Width, Height, 8))
                {
                    e.Graphics.SetClip(frame);
                    e.Graphics.DrawImageUnscaled(spectrum, 0, 0);
                }
                e.Graphics.Restore(state);
            }
            if (Focused && ShowFocusCues) Glass.FocusRing(e.Graphics, ClientRectangle);
            if (markerX >= 0)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(Color.White, 2f)) e.Graphics.DrawEllipse(p, markerX - 5, markerY - 5, 10, 10);
                using (Pen p = new Pen(Color.Black, 1f)) e.Graphics.DrawEllipse(p, markerX - 6, markerY - 6, 12, 12);
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            var key = keyData & Keys.KeyCode;
            return key == Keys.Left || key == Keys.Right || key == Keys.Down || key == Keys.Up || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int step = e.Shift ? 10 : 1;
            int x = markerX < 0 ? Width / 2 : markerX, y = markerY < 0 ? Height / 2 : markerY;
            switch (e.KeyCode)
            {
                case Keys.Left: x -= step; break;
                case Keys.Right: x += step; break;
                case Keys.Up: y -= step; break;
                case Keys.Down: y += step; break;
                default: base.OnKeyDown(e); return;
            }
            PickColor(x, y);
            e.SuppressKeyPress = true;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        internal void SyncColor(Color color)
        {
            if (color.ToArgb() == _selectedColor.ToArgb()) return;
            _selectedColor = color;
            markerX = markerY = -1;
            Invalidate();
        }

        private void PickColor(int x, int y)
        {
            if (spectrum == null) return;
            x = Math.Max(0, Math.Min(this.Width - 1, x));
            y = Math.Max(0, Math.Min(this.Height - 1, y));
            if (markerX == x && markerY == y) return;
            markerX = x; markerY = y;
            _selectedColor = spectrum.GetPixel(x, y);
            Invalidate();
            if (ColorChanged != null) ColorChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Focus(); PickColor(e.X, e.Y); } base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) PickColor(e.X, e.Y); }
    }

    // ============================================================
    //  HOTKEY KUTUSU
    // ============================================================
    public class HotkeyBox : Control
    {
        public Keys KeyValue = Keys.C;
        public bool Ctrl = true, Alt = true, Shift = false;
        private bool focusedBox = false;
        public event EventHandler HotkeyChanged;

        public HotkeyBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            this.TabStop = true;
            this.Size = new Size(232, 38);
            this.Cursor = Cursors.Hand;
            this.Font = Theme.ButtonFont;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key != Keys.Tab && key != Keys.Escape && keyData != (Keys.Alt | Keys.F4);
        }

        internal static bool IsSupportedKey(Keys key)
        {
            int value = (int)key;
            return value > 7 && value <= 254 && key != Keys.Tab && key != Keys.Escape && key != Keys.F12 &&
                key != Keys.ControlKey && key != Keys.Menu && key != Keys.ShiftKey && key != Keys.LWin && key != Keys.RWin &&
                key != Keys.LControlKey && key != Keys.RControlKey && key != Keys.LMenu && key != Keys.RMenu &&
                key != Keys.LShiftKey && key != Keys.RShiftKey;
        }
        protected override void OnMouseDown(MouseEventArgs e) { this.Focus(); base.OnMouseDown(e); }
        protected override void OnGotFocus(EventArgs e) { focusedBox = true; Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { focusedBox = false; Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            Keys kc = e.KeyCode;
            if (!IsSupportedKey(kc) || (!e.Control && !e.Alt && !e.Shift && (kc < Keys.F1 || kc > Keys.F24)))
            {
                Invalidate();
                e.SuppressKeyPress = true;
                return;
            }
            Ctrl = e.Control; Alt = e.Alt; Shift = e.Shift;
            KeyValue = kc;
            e.SuppressKeyPress = true;
            Invalidate();
            if (HotkeyChanged != null) HotkeyChanged(this, EventArgs.Empty);
        }

        public string ComboText()
        {
            StringBuilder sb = new StringBuilder();
            if (Ctrl) sb.Append("CTRL + ");
            if (Alt) sb.Append("ALT + ");
            if (Shift) sb.Append("SHIFT + ");
            sb.Append(KeyValue.ToString().ToUpper());
            return sb.ToString();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Bg);
            using (SolidBrush b = new SolidBrush(Theme.BgPanelAlt))
            using (GraphicsPath p = Draw.RoundRect(0, 0, this.Width - 1, this.Height - 1, 8))
                g.FillPath(b, p);
            using (Pen pen = new Pen(focusedBox ? Theme.Accent : Theme.Border, focusedBox ? 1.6f : 1f))
            using (GraphicsPath p = Draw.RoundRect(0, 0, this.Width - 1, this.Height - 1, 8))
                g.DrawPath(pen, p);
            string txt = focusedBox ? UiText.Get("Tuş kombinasyonuna bas...") : ComboText();
            TextRenderer.DrawText(g, txt, this.Font, this.ClientRectangle, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (focusedBox) Glass.FocusRing(g, ClientRectangle);
        }
    }

    // ============================================================
    //  KÜÇÜK GİRİŞ DIYALOĞU
    // ============================================================
    public class PromptForm : Form
    {
        private TextBox box;
        public string Value = "";

        public PromptForm(string title, string def)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(396, 169);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Theme.BgPanel;

            Panel border = new Panel();
            border.Dock = DockStyle.Fill;
            border.BackColor = Theme.BgPanel;
            this.Controls.Add(border);

            Label t = new Label();
            t.Text = title.TrimEnd(':'); t.ForeColor = Theme.Text; t.Font = new Font("Segoe UI Semibold", 17f, GraphicsUnit.Pixel);
            t.Location = new Point(20, 18); t.AutoSize = true;
            border.Controls.Add(t);

            box = new StudioTextBox { Text = def, MaxLength = 40, AccessibleName = t.Text };
            box.KeyDown += new KeyEventHandler(OnBoxKey);
            new FieldFrame(border, box, new Rectangle(20, 53, 356, 38));

            ModernButton ok = new ModernButton();
            ok.Text = UiText.Get("Tamam"); ok.Location = new Point(273, 110); ok.Size = new Size(103, 38);
            ok.Click += new EventHandler(OnOk);
            border.Controls.Add(ok);

            ModernButton cancel = new ModernButton();
            cancel.Text = UiText.Get("İptal"); cancel.Ghost = true; cancel.Location = new Point(161, 110); cancel.Size = new Size(102, 38);
            cancel.Click += new EventHandler(OnCancel);
            border.Controls.Add(cancel);

            using (var shape = Draw.RoundRect(0, 0, Width, Height, 14)) Region = new Region(shape);
            this.Shown += new EventHandler(OnShownFocus);
        }

        private void OnShownFocus(object s, EventArgs e) { box.Focus(); box.SelectAll(); }
        private void OnBoxKey(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) OnOk(s, e); else if (e.KeyCode == Keys.Escape) OnCancel(s, e); }
        private void OnOk(object s, EventArgs e) { Value = box.Text; this.DialogResult = DialogResult.OK; this.Close(); }
        private void OnCancel(object s, EventArgs e) { this.DialogResult = DialogResult.Cancel; this.Close(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Theme.Accent, 1f))
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
        }

        public static string ShowDialog(IWin32Window owner, string title, string def)
        {
            using (PromptForm f = new PromptForm(title, def))
            {
                if (f.ShowDialog(owner) == DialogResult.OK) return f.Value;
                return null;
            }
        }
    }

    // ============================================================
    //  STATUS PILL (üst bar durum göstergesi)
    // ============================================================
    public class StatusPill : ModernButton
    {
        public event EventHandler Toggled;

        public bool On
        {
            get { return Selected; }
            set
            {
                Selected = value;
                Glyph = value ? "eye" : "eye-off";
                Text = UiText.Get(value ? "Görünür" : "Gizli");
                AccessibleDescription = Text;
                if (IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
            }
        }

        public StatusPill()
        {
            AccessibleRole = AccessibleRole.CheckButton;
            Size = new Size(112, 34);
            Ghost = true;
            CornerRadius = 17;
            On = true;
        }

        protected override void OnClick(EventArgs e)
        {
            if (Toggled != null) Toggled(this, EventArgs.Empty);
            base.OnClick(e);
        }
    }

    // ============================================================
    //  ANA FORM
    // ============================================================
    public partial class MainForm : Form
    {
        [DllImport("user32.dll")] public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 0xB001;
        private const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_NOREPEAT = 0x4000;

        private const int FORM_W = 1184;
        private const int FORM_H = 716;
        private const int TITLE_H = 60;
        private const int SIDEBAR_W = 172;
        private const int PREVIEW_W = 466;
        private int BODY_H { get { return FORM_H - TITLE_H; } }
        private const int CONTENT_W = FORM_W - SIDEBAR_W - PREVIEW_W;
        private readonly bool compact;
        private int LayoutWidth { get { return compact ? SIDEBAR_W + CONTENT_W : FORM_W; } }

        private AppConfig config;
        private VcrdbSettings settings;
        private OverlayForm overlay;
        private NotifyIcon trayIcon;
        private GameProfileWatcher gameProfiles;
        private VcrdbSettings automaticProfile;
        private ToolStripMenuItem activeGameMenu;
        private ModernButton[] markerButtons;
        private ToggleSwitch roundedArms;
        private ModernSlider topLength, rightLength, bottomLength, leftLength;
        private ToolStripMenuItem overlayMenuItem;
        private Icon appIcon;
        private Bitmap titleLogo;
        private Label shortcutReadout;
        private readonly ToolTip hints = new ToolTip { InitialDelay = 450, ReshowDelay = 100 };
        private PreviewPanel preview;
        private StatusPill statusPill;

        private bool isUpdatingUI = false;
        private bool crosshairVisible = true;

        private Panel contentHost;
        private Panel[] pages;
        private NavItem[] navItems;
        private Panel slideIndicator;
        private int currentPage = 0;

        private System.Windows.Forms.Timer saveTimer;
        private System.Windows.Forms.Timer fadeTimer;
        private System.Windows.Forms.Timer navAnimTimer;
        private System.Windows.Forms.Timer pageAnimTimer;
        private int navTargetY = 0;

        // editör kontrol referansları
        private ColorSpectrumControl spectrum;
        private Panel colorPreviewBar;
        private TextBox hexBox;
        private ModernSlider slOpacity, slOutThick, slDotThick, slInLen, slInThick, slInOff, slOutLen, slOutThick2, slOutOff, slScale, slOffX, slOffY;
        private ToggleSwitch tgOutline, tgDot, tgIn, tgOut, tgTShape, tgPulse;

        private Panel galleryPanel;
        private Point galleryScroll;
        private HotkeyBox hotkeyBox;
        private ComboBox monitorSelect;
        private Label notice, previewReadout, hotkeyMessage, colorMessage, shareMessage;
        private ModernButton[] accentButtons, materialButtons;
        private bool hotkeyRegistered, closed, dirty;
        private TextBox shareOutBox, shareInBox;

        private readonly Font uiFont = Theme.BodyFont;
        private Font sliderFont = new Font("Segoe UI Semibold", 12.5f, GraphicsUnit.Pixel);

        public MainForm() : this(Screen.FromPoint(Cursor.Position).WorkingArea.Size) { }

        internal MainForm(Size available)
        {
            config = ConfigManager.Load();
            UiText.UseEnglish = config.EnglishUi;
            settings = config.Settings;
            Theme.ApplyAccent(config.Accent);
            Glass.Material = config.Material;
            Anim.ReduceMotion = config.ReduceMotion;
            Anim.Fps = config.AnimationFps;

            this.FormBorderStyle = FormBorderStyle.None;
            compact = available.Width < FORM_W + (available.Height < FORM_H ? SystemInformation.VerticalScrollBarWidth : 0);
            Size canvas = new Size(LayoutWidth, compact ? FORM_H + BODY_H : FORM_H);
            int scrollWidth = available.Height < canvas.Height ? SystemInformation.VerticalScrollBarWidth : 0;
            ClientSize = new Size(Math.Min(canvas.Width + scrollWidth, available.Width), Math.Min(canvas.Height, available.Height));
            AutoScroll = ClientSize.Width < canvas.Width || ClientSize.Height < canvas.Height;
            if (AutoScroll) AutoScrollMinSize = canvas;
            else
            {
                using (var chrome = Draw.RoundRect(0, 0, canvas.Width, canvas.Height, 19)) Region = new Region(chrome);
            }
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Theme.Bg;
            this.Text = "Starlit Crosshair";
            if (AutoScroll) Theme.DarkScrollbars(this);
            appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (appIcon != null) Icon = appIcon;
            using (Stream artwork = typeof(MainForm).Assembly.GetManifestResourceStream("Crosshair.Title.png"))
            {
                if (artwork != null)
                    using (Image image = Image.FromStream(artwork)) titleLogo = new Bitmap(image);
            }
            this.AutoScaleMode = AutoScaleMode.None;
            this.KeyPreview = false;

            overlay = new OverlayForm(settings, config.MonitorDevice);
            gameProfiles = new GameProfileWatcher(config, ApplyGameProfile);
            InitializeWorkflow();
            overlay.ScreensChanged += delegate { LoadMonitors(); UpdateScreenOffsetLabel(); };
            overlay.RenderFailed += delegate { SetNotice(UiText.Get("Katman çizilemedi. Ekran seçimini veya Windows görüntü ayarlarını kontrol et.")); };


            BuildTitleBar();
            BuildSidebar();
            BuildPreviewArea();
            BuildContent();

            saveTimer = new System.Windows.Forms.Timer();
            saveTimer.Interval = 450;
            saveTimer.Tick += new EventHandler(OnSaveTick);

            navAnimTimer = new System.Windows.Forms.Timer();
            navAnimTimer.Interval = 15;
            navAnimTimer.Tick += new EventHandler(OnNavAnim);

            pageAnimTimer = new System.Windows.Forms.Timer();
            pageAnimTimer.Interval = 15;
            pageAnimTimer.Tick += new EventHandler(OnPageAnim);

            BuildTray();
            RefreshUIFromSettings();
            SelectPage(0, false);

            VisibleChanged += OnEditorActivityChanged;
            Resize += OnEditorActivityChanged;
            this.Load += new EventHandler(OnFormLoad);
            Shown += delegate { if (AutoScroll) AutoScrollPosition = Point.Empty; };
            this.FormClosing += new FormClosingEventHandler(OnFormClosing);

            // fade-in
            this.Opacity = 0;
            fadeTimer = new System.Windows.Forms.Timer();
            fadeTimer.Interval = 15;
            fadeTimer.Tick += new EventHandler(OnFadeTick);
        }

        private void OnFormLoad(object s, EventArgs e)
        {
            trayIcon.Visible = true;
            hotkeyRegistered = RegisterCurrentHotkey();
            if (!hotkeyRegistered) ShowHotkeyFailure(UiText.Get("Kısayol kaydedilemedi. Ayarlardan başka bir kombinasyon seç."));
            FadeIn();
            overlay.SetEditorActivity(Visible && WindowState != FormWindowState.Minimized, config.BackgroundPulse);
            if (config.HoldVisibility) SetHoldVisibility(true);
            overlay.Start();
            RegisterFavoriteKeys();
            RefreshGameRules();
        }

        private void FadeIn()
        {
            if (Anim.AnimateUi) fadeTimer.Start();
            else Opacity = 1;
        }

        private void OnFadeTick(object s, EventArgs e)
        {
            if (this.Opacity < 1) { this.Opacity = Math.Min(1, this.Opacity + 0.16); }
            else { fadeTimer.Stop(); }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            PersistNow();
            if (trayIcon != null) trayIcon.Visible = false;
        }

        // ---------- ÜST BAR ----------
        protected override void Dispose(bool disposing)
        {
            if (disposing && !closed)
            {
                closed = true;
                if (hotkeyRegistered && IsHandleCreated) UnregisterHotKey(Handle, HOTKEY_ID);
                VisibleChanged -= OnEditorActivityChanged;
                Resize -= OnEditorActivityChanged;
                DisposeWorkflow();
                if (gameProfiles != null) gameProfiles.Dispose();
                if (overlay != null) overlay.Dispose();
                if (trayIcon != null)
                {
                    ContextMenuStrip menu = trayIcon.ContextMenuStrip;
                    trayIcon.Dispose();
                    if (menu != null) menu.Dispose();
                }
                foreach (var timer in new[] { saveTimer, fadeTimer, navAnimTimer, pageAnimTimer })
                    if (timer != null) timer.Dispose();
                sliderFont.Dispose();
                if (appIcon != null) appIcon.Dispose();
                if (titleLogo != null) titleLogo.Dispose();
                hints.Dispose();
            }
            base.Dispose(disposing);
        }

        private void BuildTitleBar()
        {
            Panel titleBar = new Panel();
            titleBar.Location = new Point(0, 0);
            titleBar.Size = new Size(LayoutWidth, TITLE_H);
            titleBar.BackColor = Theme.BgPanelAlt;
            titleBar.Paint += delegate(object sender, PaintEventArgs e)
            {
                var bounds = titleBar.ClientRectangle;
                Color left = Glass.Material == GlassMaterial.Gloss ? Anim.LerpColor(Theme.BgPanel, Theme.Accent, 0.065f) : Theme.BgPanel;
                using (var titleFill = new LinearGradientBrush(bounds, left, Theme.BgPanel, 8f))
                using (var seam = new Pen(Theme.Border))
                {
                    e.Graphics.FillRectangle(titleFill, bounds);
                    e.Graphics.DrawLine(seam, 0, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
                }
            };
            titleBar.MouseDown += new MouseEventHandler(TitleBar_MouseDown);
            this.Controls.Add(titleBar);

            // logo + başlık
            Panel logo = new Panel();
            logo.Size = titleLogo != null ? titleLogo.Size : new Size(48, 48);
            logo.Location = new Point(35 - logo.Width / 2, (TITLE_H - logo.Height) / 2);
            logo.BackColor = Color.Transparent;
            logo.Paint += new PaintEventHandler(LogoPaint);
            logo.MouseDown += new MouseEventHandler(TitleBar_MouseDown);
            titleBar.Controls.Add(logo);

            Label title = new Label();
            title.Text = "Starlit Crosshair";
            title.BackColor = Color.Transparent;
            title.ForeColor = Theme.Text;
            title.Font = new Font("Segoe UI Semibold", 21f, GraphicsUnit.Pixel);
            title.AutoSize = true;
            title.Location = new Point(62, 15);
            title.MouseDown += new MouseEventHandler(TitleBar_MouseDown);
            titleBar.Controls.Add(title);
            var edition = new Label
            {
                Text = "v" + Application.ProductVersion, AutoSize = true, Location = new Point(title.Right + 6, 24),
                ForeColor = Theme.TextDim, BackColor = Color.Transparent, Font = sliderFont
            };
            edition.MouseDown += TitleBar_MouseDown;
            titleBar.Controls.Add(edition);

            shortcutReadout = new Label
            {
                ForeColor = Theme.TextDim, BackColor = Color.Transparent, Font = Theme.DataFont,
                Bounds = new Rectangle(LayoutWidth - 445, 14, 194, 32), TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true
            };
            titleBar.Controls.Add(shortcutReadout);
            shortcutReadout.MouseDown += TitleBar_MouseDown;
            statusPill = new StatusPill();
            statusPill.Location = new Point(LayoutWidth - 235, (TITLE_H - statusPill.Height) / 2);
            statusPill.Toggled += new EventHandler(OnStatusToggle);
            statusPill.AccessibleName = UiText.Get("Nişangâhı göster veya gizle");
            titleBar.Controls.Add(statusPill);
            hints.SetToolTip(statusPill, statusPill.AccessibleName);

            ModernButton btnClose = MakeWinBtn("✕", UiText.Get("Çıkış"), LayoutWidth - 49);
            btnClose.Name = "WindowClose";
            btnClose.Click += new EventHandler(OnCloseClick);
            titleBar.Controls.Add(btnClose);

            ModernButton btnMin = MakeWinBtn("—", UiText.Get("Simge durumuna küçült"), LayoutWidth - 91);
            btnMin.Name = "WindowMinimize";
            btnMin.Click += new EventHandler(OnMinClick);
            titleBar.Controls.Add(btnMin);
            hints.SetToolTip(btnMin, btnMin.AccessibleName);
            hints.SetToolTip(btnClose, btnClose.AccessibleName);
        }

        private void LogoPaint(object sender, PaintEventArgs e)
        {
            if (titleLogo != null) e.Graphics.DrawImageUnscaled(titleLogo, Point.Empty);
            else e.Graphics.DrawIcon(appIcon ?? SystemIcons.Application, ((Control)sender).ClientRectangle);
        }

        private ModernButton MakeWinBtn(string text, string name, int x)
        {
            return new ModernButton
            {
                Text = text, AccessibleName = name, Ghost = true, CornerRadius = 9,
                Size = new Size(35, 30), Location = new Point(x, (TITLE_H - 30) / 2)
            };
        }

        private void OnCloseClick(object s, EventArgs e) { Close(); }
        private void OnMinClick(object s, EventArgs e) { this.WindowState = FormWindowState.Minimized; }

        private void TitleBar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { ReleaseCapture(); SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0); }
        }

        // ---------- KENAR MENÜ ----------
        private void BuildSidebar()
        {
            Panel sidebar = new Panel();
            sidebar.Location = new Point(0, TITLE_H);
            sidebar.Size = new Size(SIDEBAR_W, BODY_H);
            sidebar.BackColor = Theme.BgPanel;
            sidebar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var edge = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(edge, SIDEBAR_W-1, 0, SIDEBAR_W-1, BODY_H);
                    e.Graphics.DrawLine(edge, 19, 247, SIDEBAR_W-20, 247);
                }
            };
            this.Controls.Add(sidebar);

            slideIndicator = new Panel();
            slideIndicator.Size = new Size(4, 22);
            slideIndicator.BackColor = Theme.AccentInk;
            slideIndicator.Location = new Point(0, 40);

            sidebar.Controls.Add(slideIndicator);

            AddSidebarHeader(sidebar, UiText.Get("STÜDYO"), 26);

            navItems = new NavItem[6];
            string[] names =
            {
                UiText.Get("Editör"), UiText.Get("Profiller"), UiText.Get("Konum"),
                UiText.Get("Ekran"), UiText.Get("Ayarlar"), UiText.Get("Yardım")
            };
            string[] glyphs = { "cross", "grid", "move", "monitor", "gear", "help" };
            int[] ys = { 53, 99, 145, 191, 295, 341 };
            for (int i = 0; i < 6; i++)
            {
                NavItem ni = new NavItem(names[i], glyphs[i], i);
                ni.Location = new Point(10, ys[i]);
                ni.Width = SIDEBAR_W - 20;
                ni.Click += new EventHandler(OnNavClick);
                sidebar.Controls.Add(ni);
                navItems[i] = ni;
            }

            AddSidebarHeader(sidebar, UiText.Get("UYGULAMA"), 267);

            ModernButton hideBtn = new ModernButton();
            hideBtn.Text = UiText.Get("Tepsiye Gizle");
            hideBtn.Glyph = "tray";
            hideBtn.Location = new Point(12, compact ? 446 : BODY_H - 64);
            if (compact)
            {
                var jump = OptionButton(sidebar, UiText.Get("Vizöre Git"), 16, 399, SIDEBAR_W - 32);
                jump.Click += delegate { AutoScrollPosition = new Point(0, FORM_H - 18); };
            }
            hideBtn.Size = new Size(SIDEBAR_W - 24, 40);
            hideBtn.CornerRadius = 9;
            hideBtn.Ghost = true;
            hideBtn.Click += new EventHandler(OnHidePlay);
            sidebar.Controls.Add(hideBtn);
        }

        private Label AddSidebarHeader(Panel host, string text, int y)
        {
            Label l = new Label();
            l.Text = text; l.ForeColor = Theme.TextDim;
            l.Font = Theme.SmallFont;
            l.AutoSize = true; l.Location = new Point(18, y);
            host.Controls.Add(l);
            return l;
        }

        private void OnNavClick(object sender, EventArgs e)
        {
            NavItem ni = (NavItem)sender;
            SelectPage(ni.PageIndex, true);
        }

        private void OnEditorActivityChanged(object sender, EventArgs e)
        {
            if (closed || preview == null || !IsHandleCreated) return;
            bool active = Visible && WindowState != FormWindowState.Minimized;
            preview.SyncAnimation();
            overlay.SetEditorActivity(active, config.BackgroundPulse);
            if (active)
            {
                if (currentPage == 1 && galleryStale) RebuildGallery();
                return;
            }
            savedDesigns = null;
            if (galleryPanel != null && galleryPanel.Controls.Count > 0)
            {
                galleryScroll = galleryPanel.AutoScrollPosition;
                galleryPanel.SuspendLayout();
                try { ClearGallery(); }
                finally { galleryPanel.ResumeLayout(true); }
                galleryStale = true;
            }
            if (fadeTimer != null && fadeTimer.Enabled) { fadeTimer.Stop(); Opacity = 1; }
            if (pageAnimTimer != null) { pageAnimTimer.Stop(); if (pages != null) pages[currentPage].Left = 0; }
            if (navAnimTimer != null) { navAnimTimer.Stop(); if (slideIndicator != null) slideIndicator.Top = navTargetY; }
        }

        private void OnHidePlay(object s, EventArgs e)
        {
            if (saveTimer != null) saveTimer.Stop();
            PersistNow();
            this.Hide();
            trayIcon.Visible = true;
        }

        private void OnNavAnim(object s, EventArgs e)
        {
            int cur = slideIndicator.Top;
            int d = navTargetY - cur;
            if (Math.Abs(d) <= 2) { slideIndicator.Top = navTargetY; navAnimTimer.Stop(); }
            else slideIndicator.Top = cur + (int)Math.Round(d * 0.3, MidpointRounding.AwayFromZero);
        }

        // ---------- ÖNİZLEME ALANI ----------
        private void BuildPreviewArea()
        {
            var pv = new Panel
            {
                Location = compact ? new Point(SIDEBAR_W + (CONTENT_W-PREVIEW_W)/2, FORM_H) : new Point(FORM_W - PREVIEW_W, TITLE_H),
                Size = new Size(PREVIEW_W, BODY_H), BackColor = Theme.BgPanel
            };
            pv.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var edge = new Pen(Theme.Border))
                {
                    if (!compact) e.Graphics.DrawLine(edge, 0, 0, 0, BODY_H);
                    e.Graphics.DrawLine(edge, 24, 511, PREVIEW_W - 24, 511);
                }
            };
            Controls.Add(pv);
            MakeHeader(pv, UiText.Get("Canlı önizleme"), 19, 19);
            preview = new PreviewPanel(settings) { Location = new Point(23, 80), Size = new Size(PREVIEW_W - 46, 388), BackColor = Theme.BgPanel };
            preview.SetBackgroundMode(NightScene.Mode);
            pv.Controls.Add(preview);
            previewReadout = new Label
            {
                Font = Theme.DataFont, ForeColor = Theme.TextDim,
                Location = new Point(23, 471), Size = new Size(PREVIEW_W - 46, 38), TextAlign = ContentAlignment.MiddleCenter
            };
            pv.Controls.Add(previewReadout);
            UpdateReadout();

            if (compact)
            {
                var back = new ModernButton { Text = UiText.Get("Editöre dön"), Ghost = true,
                    Bounds = new Rectangle(16, FORM_H + 24, 140, 40) };
                Controls.Add(back);
                back.Click += delegate { AutoScrollPosition = Point.Empty; };
            }
            AddSidebarHeader(pv, UiText.Get("YAKINLAŞTIRMA"), 535);
            var backgroundHeading = AddSidebarHeader(pv, UiText.Get("ZEMİN"), 584);
            AddPreviewChoices(pv, new[] { "1×", "2×", "3×" }, 524, 1,
                delegate(int i) { preview.Zoom = i + 1; preview.Invalidate(); }, 128);

            var backdropControls = new Panel { Bounds = new Rectangle(128, 573, PREVIEW_W - 130, 36), BackColor = Theme.BgPanel };
            var testControls = new Panel { Bounds = backdropControls.Bounds, BackColor = Theme.BgPanel, Visible = false };
            pv.Controls.Add(backdropControls);
            pv.Controls.Add(testControls);
            int normalScene = NightScene.Mode, testScene = VisibilityScenes.Sky;
            AddPreviewChoices(backdropControls, new[] { UiText.Get("Gece"), UiText.Get("Optik"), UiText.Get("Dama"), UiText.Get("Açık") }, 0, 0,
                delegate(int i) { normalScene = i == 0 ? NightScene.Mode : i-1; preview.SetBackgroundMode(normalScene); }, 0);
            AddPreviewChoices(testControls, new[] { UiText.Get("Gökyüzü"), UiText.Get("Loş"), UiText.Get("Hareket") }, 0, 0,
                delegate(int i) { testScene = VisibilityScenes.Sky + i; preview.SetBackgroundMode(testScene); }, 0);
            var visibility = OptionButton(pv, UiText.Get("Görünürlük Testi"), PREVIEW_W - 177, 21, 154, "contrast");
            visibility.Name = "VisibilityTest";
            visibility.Click += delegate
            {
                visibility.Selected = !visibility.Selected;
                testControls.Visible = visibility.Selected;
                backdropControls.Visible = !visibility.Selected;
                backgroundHeading.Text = visibility.Selected ? UiText.Get("SINAMA SAHNESİ") : UiText.Get("ZEMİN");
                preview.SetBackgroundMode(visibility.Selected ? testScene : normalScene);
            };

            notice = new Label
            {
                Text = "", Font = sliderFont, ForeColor = Theme.TextDim,
                Location = new Point(24, 615), Size = new Size(PREVIEW_W - 48, 40)
            };
            pv.Controls.Add(notice);
        }

        private void AddPreviewChoices(Panel host, string[] names, int y, int selected, Action<int> apply, int left)
        {
            var buttons = new ModernButton[names.Length];
            int span = PREVIEW_W - 128 - 23;
            host.Paint += delegate(object sender, PaintEventArgs e)
            {
                Glass.SegmentTrack(e.Graphics, new Rectangle(left, y, span, 36));
            };
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                var button = new ModernButton
                {
                    Text = names[i], Ghost = true, Selected = i == selected, CornerRadius = 7, Segment = true,
                    Location = new Point(left + 3 + (span-4)*i/buttons.Length, y+3),
                    Size = new Size((span-4)*(i+1)/buttons.Length - (span-4)*i/buttons.Length - 2, 30)
                };
                buttons[i] = button;
                button.Click += delegate
                {
                    foreach (var item in buttons) item.Selected = item == button;
                    apply(index);
                };
                host.Controls.Add(button);
            }
        }


        private void UpdateReadout()
        {
            if (previewReadout == null) return;
            bool empty = !settings.DotShow && !settings.HasVisibleArms;
            if (settings.Opacity == 0 || empty)
            {
                previewReadout.ForeColor = Glass.Warning;
                previewReadout.Text = settings.Opacity == 0
                    ? UiText.Get("Görünmüyor · Opaklığı artır.")
                    : UiText.Get("Görünmüyor · Bir çizgi veya merkez aç.");
                return;
            }
            previewReadout.ForeColor = Optics.WarmInk;
            previewReadout.Text = String.Format("#{0:X6}    /    {1}%    /    X {2:+0;-0;0}   Y {3:+0;-0;0} px",
                settings.Color.ToArgb() & 0xFFFFFF, settings.Scale, settings.OffsetX, settings.OffsetY);
        }

        // ---------- İÇERİK ----------
        private void BuildContent()
        {
            contentHost = new Panel();
            contentHost.Location = new Point(SIDEBAR_W, TITLE_H);
            contentHost.Size = new Size(CONTENT_W, BODY_H);
            contentHost.BackColor = Theme.Bg;
            this.Controls.Add(contentHost);

            pages = new Panel[6];
            pages[0] = BuildEditorPage();
            pages[1] = BuildPresetsPage();
            pages[2] = BuildPositionPage();
            pages[3] = BuildDisplayPage();
            pages[4] = BuildSettingsPage();
            pages[5] = BuildHelpPage();

            for (int i = 0; i < 6; i++)
            {
                pages[i].Location = new Point(0, 0);
                pages[i].Size = new Size(CONTENT_W, BODY_H);
                pages[i].BackColor = Theme.Bg;
                pages[i].Visible = false;
                contentHost.Controls.Add(pages[i]);
            }
        }

        private Panel NewPage() { return new Panel { BackColor = Theme.Bg }; }

        private static void Dividers(Panel host, params int[] rows)
        {
            host.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var edge = new Pen(Theme.Border))
                    foreach (int y in rows) e.Graphics.DrawLine(edge, 28, y, CONTENT_W - 28, y);
            };
        }

        private Label Description(Panel host, string text, int y, int height)
        {
            var label = new Label
            {
                Text = text, UseMnemonic = false, Font = uiFont, ForeColor = Theme.TextDim,
                Bounds = new Rectangle(28, y, CONTENT_W-56, height)
            };
            host.Controls.Add(label);
            return label;
        }

        private Label MakeHeader(Panel host, string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text; l.ForeColor = Theme.Text; l.Font = Theme.HeadingFont;
            l.AutoSize = true; l.Location = new Point(x, y);
            host.Controls.Add(l);
            return l;
        }

        private Label MakeSection(Panel host, string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text; l.ForeColor = Theme.AccentInk;
            l.Tag = "accent-text"; l.Font = sliderFont;
            l.AutoSize = true; l.Location = new Point(x, y);
            host.Controls.Add(l);
            return l;
        }

        private Label MakeRowLabel(Panel host, string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text; l.ForeColor = Theme.TextDim; l.Font = uiFont;
            l.AutoSize = true; l.Location = new Point(x, y + 5);
            host.Controls.Add(l);
            return l;
        }

        private ModernSlider AddSlider(Panel host, string label, int x, int y, int min, int max, string suffix)
        {
            MakeRowLabel(host, label, x, y);
            ModernSlider sl = new ModernSlider();
            sl.AccessibleName = label;
            sl.Location = new Point(x + 132, y);
            sl.Width = CONTENT_W - x - 160; sl.Height = 30;
            sl.Minimum = min; sl.Maximum = max; sl.Suffix = suffix;
            sl.Font = Theme.DataFont;
            hints.SetToolTip(sl, UiText.Get("Değere tıkla veya Enter ile sayı gir.") + "  " + min + " – " + max + suffix);
            host.Controls.Add(sl);
            return sl;
        }

        private ToggleSwitch AddToggle(Panel host, string label, int x, int y)
        {
            var caption = MakeRowLabel(host, label, x, y);
            ToggleSwitch t = new ToggleSwitch();
            caption.Cursor = Cursors.Hand;
            caption.Click += delegate { if (t.Enabled) { t.Focus(); t.Checked = !t.Checked; } };
            t.AccessibleName = label;
            t.Location = new Point(x + 132, y);
            host.Controls.Add(t);
            return t;
        }

        // ----- Sayfa 0: Editör -----
        private Panel BuildEditorPage()
        {
            Panel page = NewPage();
            int px = 28;

            MakeHeader(page, UiText.Get("Nişangâh editörü"), px - 4, 19);
            TabStrip tabs = new TabStrip(new[]
            {
                UiText.Get("Genel"), UiText.Get("Merkez"), UiText.Get("İç çizgiler"),
                UiText.Get("Dış çizgiler"), UiText.Get("Şekil")
            });
            tabs.Location = new Point(px, 80);
            tabs.Size = new Size(CONTENT_W - px * 2, 42);
            page.Controls.Add(tabs);

            Panel[] sub = new Panel[5];
            for (int i = 0; i < sub.Length; i++)
            {
                sub[i] = new Panel();
                sub[i].Location = new Point(0, 148);
                sub[i].Size = new Size(CONTENT_W, 424);
                sub[i].BackColor = Theme.Bg;
                sub[i].Visible = (i == 0);
                page.Controls.Add(sub[i]);
            }
            tabs.SelectedIndexChanged += delegate (object s, EventArgs e)
            {
                for (int i = 0; i < sub.Length; i++) sub[i].Visible = (i == tabs.SelectedIndex);
            };

            // --- GENEL ---
            Panel g0 = sub[0];
            Dividers(g0, 213, 355);
            MakeRowLabel(g0, UiText.Get("Renk"), px, 2).ForeColor = Theme.Text;
            MakeRowLabel(g0, "HEX", px + 319, 2).Font = sliderFont;
            spectrum = new ColorSpectrumControl();
            spectrum.Location = new Point(px, 43); spectrum.Size = new Size(CONTENT_W-2*px, 62);
            hints.SetToolTip(spectrum, UiText.Get("Ok tuşlarıyla seç. Shift ile 10 adım ilerle."));
            spectrum.ColorChanged += new EventHandler(OnSpectrumChanged);
            g0.Controls.Add(spectrum);

            colorPreviewBar = new Panel();
            colorPreviewBar.Location = new Point(CONTENT_W-px-124, 4); colorPreviewBar.Size = new Size(23, 23);
            using (var edge = Draw.RoundRect(0, 0, 23, 23, 6)) colorPreviewBar.Region = new Region(edge);
            colorPreviewBar.BackColor = settings.Color;
            g0.Controls.Add(colorPreviewBar);

            Color[] sw = { Color.White, Color.Black, Color.Red, Color.FromArgb(255,132,24),
                Color.Yellow, Color.Lime, Color.Cyan, Color.DeepSkyBlue, Color.FromArgb(130,105,255), Color.Magenta,
                Color.HotPink, Color.FromArgb(255,229,220) };
            for (int i = 0; i < sw.Length; i++)
            {
                var s = new ColorSwatch(sw[i]);
                s.Location = new Point(px + i * 42, 117); s.Size = new Size(28, 28);

                Color cc = sw[i];
                s.Click += delegate (object o, EventArgs e) { SetColor(cc); };
                hints.SetToolTip(s, s.AccessibleName);
                g0.Controls.Add(s);
            }

            hexBox = new StudioTextBox { TextAlign = HorizontalAlignment.Center, Font = Theme.DataFont };
            hexBox.AccessibleName = UiText.Get("Onaltılık renk kodu");
            hexBox.MaxLength = 7;
            hints.SetToolTip(hexBox, UiText.Get("Renk kodunu yazıp Enter’a bas."));
            hexBox.KeyDown += new KeyEventHandler(OnHexKey);
            new FieldFrame(g0, hexBox, new Rectangle(CONTENT_W - px - 91, 0, 91, 32));
            colorMessage = new Label
            {
                Font = sliderFont, ForeColor = Glass.Warning, AutoSize = true,
                Location = new Point(px + 140, 6)
            };
            g0.Controls.Add(colorMessage);

            slOpacity = AddSlider(g0, UiText.Get("Opaklık"), px, 165, 0, 255, "");
            slOpacity.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.Opacity = slOpacity.Value; Pushed(); } };

            tgOutline = AddToggle(g0, UiText.Get("Dış Hat"), px, 230);
            tgOutline.CheckedChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OutlineShow = tgOutline.Checked; slOutThick.Enabled = tgOutline.Checked; Pushed(); } };

            slOutThick = AddSlider(g0, UiText.Get("Hat Kalınlığı"), px, 271, 1, 6, "px");
            slOutThick.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OutlineThick = slOutThick.Value; Pushed(); } };

            slScale = AddSlider(g0, UiText.Get("Global Boyut"), px, 312, 50, 300, "%");
            slScale.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.Scale = slScale.Value; if (positionScaleSlider != null) positionScaleSlider.SetValueSilent(slScale.Value); Pushed(); } };

            tgTShape = AddToggle(g0, UiText.Get("T-Şekli"), px, 379);
            tgTShape.CheckedChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.TShape = tgTShape.Checked; Pushed(); } };

            tgPulse = AddToggle(g0, UiText.Get("Nabız efekti"), px + 262, 379);
            tgPulse.CheckedChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.Pulse = tgPulse.Checked; Pushed(); } };
            var quickSave = OptionButton(page, UiText.Get("Profil Olarak Kaydet"), px + 235, 594, 255, "plus");
            quickSave.Height = 44;
            quickSave.Ghost = false;
            quickSave.Click += OnSaveProfile;
            quickSave.BringToFront();
            AddEditorActions(page, px);

            // --- MERKEZ ---
            Panel g1 = sub[1];
            MakeSection(g1, UiText.Get("MERKEZ NOKTA"), px, 10);
            Dividers(g1, 153);
            AddComponentGuide(g1, 1, UiText.Get("Merkez işareti"), UiText.Get("Şekil sekmesinden kare, halka veya elmas seç. Bir şekil seçtiğinde merkez işareti açılır."), 193);
            tgDot = AddToggle(g1, UiText.Get("Göster"), px, 40);
            tgDot.CheckedChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.DotShow = tgDot.Checked; Pushed(); } };
            slDotThick = AddSlider(g1, UiText.Get("Boyut"), px, 84, 1, 24, "px");
            slDotThick.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.DotThick = slDotThick.Value; Pushed(); } };

            // --- İÇ ---
            Panel g2 = sub[2];
            MakeSection(g2, UiText.Get("İÇ ÇİZGİLER"), px, 10);
            Dividers(g2, 243);
            AddComponentGuide(g2, 2, UiText.Get("İç çizgiler"), UiText.Get("Boşluk ayarı, çizgilerin merkezden ne kadar uzakta başlayacağını belirler."), 274);
            tgIn = AddToggle(g2, UiText.Get("Göster"), px, 40);
            tgIn.CheckedChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.InShow = tgIn.Checked; Pushed(); } };
            slInLen = AddSlider(g2, UiText.Get("Uzunluk"), px, 90, 0, 30, "px");
            slInLen.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.InLen = slInLen.Value; Pushed(); } };
            slInThick = AddSlider(g2, UiText.Get("Kalınlık"), px, 138, 1, 12, "px");
            slInThick.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.InThick = slInThick.Value; Pushed(); } };
            slInOff = AddSlider(g2, UiText.Get("Boşluk"), px, 186, 0, 30, "px");
            slInOff.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.InOff = slInOff.Value; Pushed(); } };

            // --- DIŞ ---
            Panel g3 = sub[3];
            MakeSection(g3, UiText.Get("DIŞ ÇİZGİLER"), px, 10);
            Dividers(g3, 243);
            AddComponentGuide(g3, 3, UiText.Get("Dış çizgiler"), UiText.Get("Dış çizgileri ikinci bir katman olarak kullan. Boşluğu artırarak iç çizgilerden ayırabilirsin."), 274);
            tgOut = AddToggle(g3, UiText.Get("Göster"), px, 40);
            tgOut.CheckedChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OutShow = tgOut.Checked; Pushed(); } };
            slOutLen = AddSlider(g3, UiText.Get("Uzunluk"), px, 90, 0, 30, "px");
            slOutLen.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OutLen = slOutLen.Value; Pushed(); } };
            slOutThick2 = AddSlider(g3, UiText.Get("Kalınlık"), px, 138, 1, 12, "px");
            slOutThick2.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OutThick = slOutThick2.Value; Pushed(); } };
            slOutOff = AddSlider(g3, UiText.Get("Boşluk"), px, 186, 0, 60, "px");
            slOutOff.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OutOff = slOutOff.Value; Pushed(); } };

            BuildShapeEditor(sub[4], px);
            return page;
        }

        private void AddComponentGuide(Panel host, int part, string title, string hint, int top)
        {
            var example = new Panel { Bounds = new Rectangle(28, top, 126, 126), AccessibleName = title };
            example.Paint += delegate(object sender, PaintEventArgs e)
            {
                Glass.Card(e.Graphics, example.ClientRectangle, 12, Theme.BgPanel, false);
                var component = new VcrdbSettings { OutlineShow = false, DotThick = 6,
                    InLen = 9, InOff = 6, InThick = 3, OutLen = 6, OutThick = 2, OutOff = 18 };
                for (int i = 1; i <= 3; i++)
                {
                    component.Color = part == i ? Theme.Accent : Theme.Track;
                    component.DotShow = i == 1;
                    component.InShow = i == 2;
                    component.OutShow = i == 3;
                    CrosshairRenderer.Render(e.Graphics, 63, 63, component, 2f);
                }
            };
            host.Controls.Add(example);
            MakeRowLabel(host, title, 173, top + 6).Font = Theme.NavFont;
            var text = Description(host, hint, top + 41, 83);
            text.Left = 173;
            text.Width = CONTENT_W - text.Left - 28;
        }

        private void BuildShapeEditor(Panel host, int x)
        {
            MakeSection(host, UiText.Get("MERKEZ İŞARETİ"), x, 11);
            string[] names = { UiText.Get("Kare"), UiText.Get("Halka"), UiText.Get("Elmas") };
            markerButtons = new ModernButton[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var option = OptionButton(host, names[i], x + 87 * i, 38, 79);
                markerButtons[i] = option;
                option.Selected = (int)settings.Marker == index;
                option.Click += delegate
                {
                    settings.Marker = (CenterShape)index;
                    settings.DotShow = true;
                    tgDot.SetCheckedSilent(true);
                    UpdateMarkerButtons();
                    Pushed();
                };
            }

            roundedArms = AddToggle(host, UiText.Get("Yuvarlak uçlar"), x + 268, 41);
            roundedArms.CheckedChanged += delegate { settings.RoundedArms = roundedArms.Checked; Pushed(); };

            MakeSection(host, UiText.Get("DÖRT KOLUN UZUNLUĞU"), x, 98);
            MakeRowLabel(host, UiText.Get("İç ve dış çizgilere uygulanır. %0 ilgili kolu gizler."), x, 121);
            topLength = AddArmSlider(host, UiText.Get("Üst"), x, 164, value => settings.TopLength = value);
            rightLength = AddArmSlider(host, UiText.Get("Sağ"), x, 203, value => settings.RightLength = value);
            bottomLength = AddArmSlider(host, UiText.Get("Alt"), x, 242, value => settings.BottomLength = value);
            leftLength = AddArmSlider(host, UiText.Get("Sol"), x, 281, value => settings.LeftLength = value);
            doubleOutline = AddToggle(host, UiText.Get("Çift renk dış hat"), x + 166, 329);
            doubleOutline.CheckedChanged += delegate
            {
                settings.DoubleOutline = doubleOutline.Checked;
                if (doubleOutline.Checked)
                {
                    settings.OutlineShow = true;
                    tgOutline.SetCheckedSilent(true);
                    slOutThick.Enabled = true;
                }
                Pushed();
            };
            var reset = OptionButton(host, UiText.Get("Kolları Eşitle"), x, 325, 141);
            reset.Click += delegate
            {
                settings.TopLength = settings.RightLength = settings.BottomLength = settings.LeftLength = 100;
                RefreshUIFromSettings();
                Pushed();
            };
        }

        private void UpdateMarkerButtons()
        {
            if (markerButtons == null) return;
            for (int i = 0; i < markerButtons.Length; i++)
                markerButtons[i].Selected = (int)settings.Marker == i;
        }

        private ModernSlider AddArmSlider(Panel host, string label, int x, int y, Action<int> apply)
        {
            var slider = AddSlider(host, label, x, y, 0, 200, "%");
            slider.ValueChanged += delegate
            {
                if (isUpdatingUI) return;
                apply(slider.Value);
                Pushed();
            };
            return slider;
        }

        private void OnSpectrumChanged(object s, EventArgs e)
        {
            if (!isUpdatingUI && settings.Color.ToArgb() != spectrum.SelectedColor.ToArgb()) SetColor(spectrum.SelectedColor);
        }

        private void OnHexKey(object s, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            string hex = hexBox.Text.Trim().TrimStart('#');
            if (hex.Length == 3) hex = String.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]);
            int rgb;
            if (hex.Length == 6 && Int32.TryParse(hex, System.Globalization.NumberStyles.AllowHexSpecifier,
                System.Globalization.CultureInfo.InvariantCulture, out rgb))
            {
                SetColor(Color.FromArgb(unchecked((int)0xFF000000) | rgb));
                return;
            }
            colorMessage.Text = UiText.Get("Örnek: #FFE5DC");
            hexBox.SelectAll();
        }


        private void SetColor(Color c)
        {
            settings.Color = c;
            colorMessage.Text = "";
            isUpdatingUI = true;
            spectrum.SyncColor(c);
            if (colorPreviewBar != null) colorPreviewBar.BackColor = c;
            if (hexBox != null) hexBox.Text = "#" + (c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"));
            isUpdatingUI = false;
            Pushed();
        }

        // ----- Sayfa 1: Presetler -----
        private Panel BuildPresetsPage()
        {
            Panel page = NewPage();
            MakeHeader(page, UiText.Get("Profil galerisi"), 24, 19);
            var save = OptionButton(page, UiText.Get("Profili Kaydet"), CONTENT_W - 182, 20, 154, "plus");
            save.Ghost = false;
            save.Click += OnSaveProfile;
            galleryPanel = new Panel();
            AddLibraryTools(page);
            Dividers(page, 177);
            Description(page, UiText.Get("Uygulamak için seç. Kayıtlı profillerin menüsünü sağ tıkla aç."), 194, 30).Font = sliderFont;
            galleryPanel.Location = new Point(28, 229);
            galleryPanel.Size = new Size(CONTENT_W - 45, BODY_H - 242);
            galleryPanel.BackColor = Theme.Bg;
            galleryPanel.AutoScroll = true;
            Theme.DarkScrollbars(galleryPanel);
            page.Controls.Add(galleryPanel);
            return page;
        }

        private void ClearGallery()
        {
            while (galleryPanel.Controls.Count > 0)
                galleryPanel.Controls[galleryPanel.Controls.Count - 1].Dispose();
        }

        private void RebuildGallery()
        {
            if (galleryPanel == null) return;
            galleryStale = false;
            string query = profileSearch == null ? "" : profileSearch.Text;
            bool favoritesOnly = favoritesFilter != null && favoritesFilter.Selected;
            const int columns = 4, cardHeight = 112, gap = 10;
            int cardWidth = (galleryPanel.Width - SystemInformation.VerticalScrollBarWidth - (columns-1)*gap) / columns;
            int y = 0, column = 0, shown = 0;
            galleryPanel.SuspendLayout();
            try
            {
                galleryPanel.AutoScrollPosition = Point.Empty;
                ClearGallery();

                Action<string> startGroup = label =>
                {
                    if (column > 0) { column = 0; y += cardHeight + gap; }
                    MakeSection(galleryPanel, label, 2, y);
                    y += 25;
                };
                Action<string, VcrdbSettings, string> add = (label, design, savedName) =>
                {
                    var card = new PresetCard(label, design, savedName)
                    {
                        Location = new Point(column * (cardWidth + gap), y),
                        Size = new Size(cardWidth, cardHeight)
                    };
                    card.Activated += delegate { ApplySettingsObject(design); };
                    SetupProfileCard(card, savedName);
                    galleryPanel.Controls.Add(card);
                    shown++;
                    if (++column == columns) { column = 0; y += cardHeight + gap; }
                };

                bool personal = false;
                foreach (var profile in SavedDesigns())
                {
                    if (!config.Library.Matches(profile.Key, query, favoritesOnly)) continue;
                    if (!personal) { startGroup(favoritesOnly ? UiText.Get("FAVORİLERİM") : UiText.Get("PROFİLLERİM")); personal = true; }
                    string label = (config.Library.Favorites.Contains(profile.Key) ? "★ " : "") + profile.Key;
                    add(label, profile.Value, profile.Key);
                }

                if (!favoritesOnly)
                {
                    bool builtIn = false;
                    for (int i = 0; i < PresetNames.Length; i++)
                    {
                        string name = UiText.Get(PresetNames[i]);
                        if (name.IndexOf(query.Trim(), StringComparison.CurrentCultureIgnoreCase) < 0) continue;
                        if (!builtIn) { startGroup(UiText.Get("YERLEŞİK TASARIMLAR")); builtIn = true; }
                        add(name, BuildPreset(i), null);
                    }
                }

                if (shown == 0)
                    MakeRowLabel(galleryPanel, favoritesOnly ? UiText.Get("Eşleşen favori profil yok.") : UiText.Get("Eşleşen profil bulunamadı."), 2, 4);
            }
            finally { galleryPanel.ResumeLayout(true); }
            if (!galleryScroll.IsEmpty)
            {
                galleryPanel.AutoScrollPosition = new Point(-galleryScroll.X, -galleryScroll.Y);
                galleryScroll = Point.Empty;
            }
        }

        private void OnSaveProfile(object s, EventArgs e)
        {
            string name = PromptForm.ShowDialog(this, UiText.Get("Profil adı:"), UiText.Get("Yeni Profil"));
            if (name == null || name.Trim().Length == 0) return;
            name = name.Trim();
            if (!ConfigManager.IsValidProfileName(name))
            {
                ShowProfileError(UiText.Get("1–40 karakterli geçerli bir dosya adı kullan."));
                return;
            }
            if (ConfigManager.ProfileExists(name) && DarkMessage.Show(this, string.Format(UiText.Get("'{0}' güncellensin mi?"), name),
                UiText.Get("Profili güncelle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try { ConfigManager.SaveProfile(name, settings); }
            catch (IOException) { ShowProfileError(UiText.Get("Profil kaydedilemedi.")); return; }
            catch (UnauthorizedAccessException) { ShowProfileError(UiText.Get("Profili kaydetme izni yok.")); return; }
            ProfilesChanged();
        }

        private void ProfilesChanged()
        {
            savedDesigns = null;
            galleryStale = true;
            RegisterFavoriteKeys();
            if (currentPage == 1 && Visible && WindowState != FormWindowState.Minimized) RebuildGallery();
            RebuildTrayMenu();
            RefreshGameRules();
        }

        private void EditGameRules(object sender, EventArgs e)
        {
            using (var dialog = new GameRulesDialog(config.GameProfiles, ConfigManager.ListProfiles()))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                config.GameProfiles.Clear();
                foreach (var item in dialog.Rules) config.GameProfiles.Add(item.Key, item.Value);
            }
            RefreshGameRules();
            ScheduleSave();
        }

        private void RefreshGameRules()
        {
            if (!gameProfiles.RefreshRules()) SetNotice(UiText.Get("Windows, oyun profili algılamasını başlatamadı."));
        }

        private void ApplyGameProfile(VcrdbSettings selected, string name)
        {
            automaticProfile = selected;
            temporaryFavorite = null;
            if (!calibrating) overlay.UpdateSettings(EffectiveDesign);
            if (activeGameMenu != null)
            {
                activeGameMenu.Available = name != null;
                activeGameMenu.Text = name == null ? "" : UiText.Get("Oyun profili: ") + name;
            }
        }

        private const string ProfilePackFilter = "Crosshair profil paketi (*.vcpak)|*.vcpak";

        private void ImportProfilePack(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog { Filter = UiText.Get(ProfilePackFilter), CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var pack = ProfilePack.Read(dialog.FileName);
                    ProfilePack.ImportResult result;
                    using (var previewPack = new PackPreviewDialog(pack, Screen.FromControl(this).WorkingArea.Size))
                    {
                        if (previewPack.ShowDialog(this) != DialogResult.OK) return;
                        result = pack.Import(previewPack.Selected);
                    }
                    if (result.Imported > 0) ProfilesChanged();
                    DarkMessage.Show(this, String.Format(UiText.Get("{0} eklendi · {1} aynı ad korundu · {2} yazılamadı"),
                        result.Imported, result.Skipped, result.Failed), UiText.Get("Profil paketi"),
                        MessageBoxButtons.OK, result.Failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }
                catch (FormatException) { ShowProfileError(UiText.Get("Paket biçimi geçersiz veya dosya sınırları aşıldı.")); }
                catch (DecoderFallbackException) { ShowProfileError(UiText.Get("Paket metni okunamadı.")); }
                catch (IOException) { ShowProfileError(UiText.Get("Profil paketi okunamadı.")); }
                catch (UnauthorizedAccessException) { ShowProfileError(UiText.Get("Profil paketini okumak için izin yok.")); }
            }
        }

        private void ExportProfilePack(object sender, EventArgs e)
        {
            using (var dialog = new SaveFileDialog
            {
                Filter = UiText.Get(ProfilePackFilter), DefaultExt = "vcpak", FileName = UiText.Get("Crosshair-profilleri")
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    int count = ProfilePack.Export(dialog.FileName);
                    SetNotice(count == 0 ? UiText.Get("Paket için önce bir profil kaydet.")
                        : string.Format(UiText.Get("{0} profil pakete kaydedildi."), count));
                }
                catch (IOException) { ShowProfileError(UiText.Get("Paket kaydedilemedi. Dosya yolunu ve profil sayısını kontrol et.")); }
                catch (UnauthorizedAccessException) { ShowProfileError(UiText.Get("Bu dosyaya yazmak için izin yok.")); }
            }
        }

        private void ShowProfileError(string message)
        {
            DarkMessage.Show(this, message, UiText.Get("Profil"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private VcrdbSettings BuildPreset(int index)
        {
            if (index >= 9) return ContrastPreset(index);
            VcrdbSettings s = new VcrdbSettings();
            if (index == 0) { s.Color = Color.Cyan; s.OutlineShow = false; s.DotShow = false; s.InShow = true; s.InLen = 5; s.InThick = 2; s.InOff = 3; s.OutShow = false; }
            else if (index == 1) { s.Color = Color.Lime; s.OutlineShow = true; s.OutlineThick = 1; s.DotShow = false; s.InShow = true; s.InLen = 9; s.InThick = 3; s.InOff = 6; s.OutShow = false; }
            else if (index == 2) { s.Color = Color.Cyan; s.OutlineShow = true; s.OutlineThick = 1; s.DotShow = true; s.DotThick = 3; s.InShow = false; s.OutShow = false; }
            else if (index == 3) { s.Color = Color.White; s.OutlineShow = false; s.DotShow = false; s.InShow = true; s.InLen = 3; s.InThick = 2; s.InOff = 0; s.OutShow = false; }
            else if (index == 4) { s.Color = Color.FromArgb(0, 255, 100); s.OutlineShow = true; s.OutlineThick = 1; s.DotShow = false; s.InShow = true; s.InLen = 6; s.InThick = 2; s.InOff = 4; s.OutShow = false; }
            else if (index == 5) { s.Color = Color.Red; s.OutlineShow = true; s.OutlineThick = 1; s.DotShow = true; s.DotThick = 4; s.InShow = false; s.OutShow = false; }
            else if (index == 6) { s.Color = Color.White; s.OutlineShow = true; s.OutlineThick = 1; s.DotShow = false; s.InShow = true; s.InLen = 8; s.InThick = 3; s.InOff = 4; s.TShape = true; s.OutShow = false; }
            else if (index == 7) { s.Color = Color.Lime; s.OutlineShow = true; s.OutlineThick = 1; s.DotShow = true; s.DotThick = 2; s.InShow = true; s.InLen = 7; s.InThick = 2; s.InOff = 5; s.OutShow = false; }
            else if (index == 8) { s.Color = Color.Yellow; s.OutlineShow = true; s.OutlineThick = 1; s.DotShow = true; s.DotThick = 2; s.InShow = true; s.InLen = 14; s.InThick = 1; s.InOff = 10; s.OutShow = true; s.OutLen = 4; s.OutThick = 1; s.OutOff = 20; }
            return s;
        }

        // ----- Sayfa 2: Pozisyon -----
        private Panel BuildPositionPage()
        {
            Panel page = NewPage();
            int px = 28;
            MakeHeader(page, UiText.Get("Pozisyon ve Boyut"), px - 4, 19);
            Dividers(page, 219, 411);
            MakeSection(page, UiText.Get("MERKEZDEN KAYDIRMA"), px, 88);

            slOffX = AddSlider(page, UiText.Get("Yatay (X)"), px, 120, -300, 300, "px");
            slOffX.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OffsetX = slOffX.Value; Pushed(); } };
            slOffY = AddSlider(page, UiText.Get("Dikey (Y)"), px, 167, -300, 300, "px");
            slOffY.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.OffsetY = slOffY.Value; Pushed(); } };

            MakeSection(page, UiText.Get("BOYUT"), px, 245);
            ModernSlider scale2 = AddSlider(page, UiText.Get("Global Boyut"), px, 277, 50, 300, "%");
            scale2.ValueChanged += delegate (object s, EventArgs e) { if (!isUpdatingUI) { settings.Scale = scale2.Value; if (slScale != null) slScale.SetValueSilent(scale2.Value); Pushed(); } };
            // slScale değişince bu da güncellensin
            this.positionScaleSlider = scale2;

            ModernButton reset = new ModernButton();
            reset.Text = UiText.Get("Ortala / Sıfırla");
            reset.Glyph = "undo";
            reset.Ghost = true;
            reset.Location = new Point(CONTENT_W - px - 151, 20);
            reset.Size = new Size(151, 36);
            reset.Click += delegate (object s, EventArgs e)
            {
                settings.OffsetX = 0; settings.OffsetY = 0; settings.Scale = 100;
                RefreshUIFromSettings(); Pushed();
            };
            page.Controls.Add(reset);

            Description(page, UiText.Get("Nişangâhı ekran merkezine göre kaydır. Yön tuşlarıyla tek piksel hassasiyetinde ayar yapabilirsin."), 335, 64);
            MakeSection(page, UiText.Get("EKRANA ÖZEL DÜZELTME"), px, 439);
            screenOffsetLabel = MakeRowLabel(page, "", px, 470);
            screenOffsetLabel.Font = Theme.DataFont;
            UpdateScreenOffsetLabel();
            Description(page, UiText.Get("Hedef ekranı Ekran sayfasından değiştir."), 513, 40);
            OptionButton(page, UiText.Get("Piksel Kalibrasyonu"), px, 565, 198, "cross").Click += OpenCalibration;
            return page;
        }
        private ModernSlider positionScaleSlider;

        // ----- Sayfa 3: Görüntü Modu -----
        private Panel BuildDisplayPage()
        {
            Panel page = NewPage();
            int px = 28;
            MakeHeader(page, UiText.Get("Ekran ve katman"), px-4, 19);
            MakeSection(page, UiText.Get("HEDEF EKRAN"), px, 87);

            monitorSelect = new StudioPicker
            {
                Location = new Point(px, 113), Width = 490, AccessibleName = UiText.Get("Hedef ekran")
            };
            monitorSelect.SelectionChangeCommitted += delegate
            {
                MonitorChoice selected = monitorSelect.SelectedItem as MonitorChoice;
                if (selected == null) return;
                config.MonitorDevice = selected.Device;
                overlay.SetMonitor(selected.Device);
                UpdateScreenOffsetLabel();
                ScheduleSave();
            };
            page.Controls.Add(monitorSelect);
            LoadMonitors();

            MakeSection(page, UiText.Get("OYUN PENCERESİ"), px, 165);
            Label info = new Label
            {
                Text = UiText.Get("Kenarlıksız veya pencereli oyun modunu kullan.\n\n"
                    + "Özel tam ekran modunda nişangâh görünmeyebilir.\n\n"
                    + "Seçili monitör ayrılırsa katman birincil ekrana geçer."),
                ForeColor = Theme.TextDim, Font = uiFont, Location = new Point(px, 197),
                Size = new Size(CONTENT_W - 55, 125)
            };
            page.Controls.Add(info);
            Dividers(page, 309, 556);
            MakeSection(page, UiText.Get("PERFORMANS"), px, 337);
            MakeRowLabel(page, UiText.Get("Animasyon hızı"), px, 377);
            var rates = new List<ModernButton>();
            foreach (int rate in new[] { 15, 30, 60 })
            {
                var choice = OptionButton(page, rate + " FPS", px + 162 + 112 * rates.Count, 374, 104);
                rates.Add(choice);
                choice.Selected = config.AnimationFps == rate;
                choice.Click += delegate
                {
                    if (config.AnimationFps == rate) return;
                    config.AnimationFps = Anim.Fps = rate;
                    foreach (var item in rates) item.Selected = item == choice;
                    preview.SyncAnimation();
                    overlay.SyncFrameRate();
                    ScheduleSave();
                };
            }
            var hint = MakeRowLabel(page, UiText.Get("Hedef hız yalnızca nabız efekti ve hareketli zemin için geçerlidir."), px, 418);
            hint.Font = sliderFont;
            var reduced = AddToggle(page, UiText.Get("Hareketi azalt"), px, 470);
            reduced.Name = "ReduceMotion";
            reduced.SetCheckedSilent(config.ReduceMotion);
            reduced.CheckedChanged += delegate
            {
                config.ReduceMotion = Anim.ReduceMotion = reduced.Checked;
                if (reduced.Checked)
                {
                    reduced.SetCheckedSilent(true);
                    SelectPage(currentPage, false);
                }
                ScheduleSave();
            };
            MakeRowLabel(page, UiText.Get("Menü, anahtar ve kaydırıcı animasyonlarını kapatır."), px, 505).Font = sliderFont;
            var trayHint = MakeRowLabel(page, UiText.Get("Düşük tüketim için arka plan nabzını kapatıp tepsiye gizle."), px, 574);
            trayHint.Font = sliderFont;
            return page;
        }

        private sealed class MonitorChoice
        {
            internal readonly string Device;
            private readonly string label;
            internal MonitorChoice(string device, string label) { Device = device; this.label = label; }
            public override string ToString() { return label; }
        }

        private void LoadMonitors()
        {
            monitorSelect.BeginUpdate();
            try
            {
                monitorSelect.Items.Clear();
                monitorSelect.Items.Add(new MonitorChoice("", UiText.Get("Otomatik · Birincil ekran")));
                int selected = 0;
                foreach (Screen screen in Screen.AllScreens)
                {
                    string name = screen.DeviceName.Substring(screen.DeviceName.LastIndexOf('\\') + 1);
                    monitorSelect.Items.Add(new MonitorChoice(screen.DeviceName, name + " · " +
                        screen.Bounds.Width + " × " + screen.Bounds.Height + (screen.Primary ? UiText.Get(" · Birincil") : "")));
                    if (!String.IsNullOrEmpty(config.MonitorDevice) && screen.DeviceName == config.MonitorDevice)
                        selected = monitorSelect.Items.Count - 1;
                }
                if (selected == 0 && !String.IsNullOrEmpty(config.MonitorDevice))
                {
                    monitorSelect.Items.Add(new MonitorChoice(config.MonitorDevice, UiText.Get("Bağlantı yok · Birincil ekran kullanılıyor")));
                    selected = monitorSelect.Items.Count - 1;
                }
                monitorSelect.SelectedIndex = selected;
            }
            finally { monitorSelect.EndUpdate(); }
        }

        // ----- Sayfa 4: Ayarlar -----
        private Panel BuildSettingsPage()
        {
            Panel page = NewPage();
            int px = 28;
            MakeHeader(page, UiText.Get("Ayarlar"), px-4, 19);
            AddLanguageChoice(page, px);
            var tabs = new TabStrip(new[] { UiText.Get("Görünüm"), UiText.Get("Kısayollar"), UiText.Get("Paylaşım") })
            {
                Name = "SettingsTabs", AccessibleName = UiText.Get("Ayarlar"),
                Bounds = new Rectangle(px, 80, CONTENT_W - 2*px, 42)
            };
            page.Controls.Add(tabs);
            Panel[] panes = { NewPage(), NewPage(), NewPage() };
            foreach (var pane in panes)
            {
                pane.Bounds = new Rectangle(0, 150, CONTENT_W, BODY_H - 150);
                pane.Visible = pane == panes[0];
                page.Controls.Add(pane);
            }
            tabs.SelectedIndexChanged += delegate
            {
                for (int i = 0; i < panes.Length; i++) panes[i].Visible = tabs.SelectedIndex == i;
            };
            BuildAppearance(panes[0], px);
            BuildShortcuts(panes[1], px);
            BuildSharing(panes[2], px);
            return page;
        }

        private void BuildAppearance(Panel page, int px)
        {
            Dividers(page, 218);
            MakeSection(page, UiText.Get("CAM MALZEMESİ"), px, 5);
            var materials = new[] { GlassMaterial.Gloss, GlassMaterial.Quiet, GlassMaterial.Technical };
            var materialNames = new[] { UiText.Get("Parlak Cam"), UiText.Get("Sade Lüks"), UiText.Get("Teknik Lüks") };
            materialButtons = new ModernButton[materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                var button = OptionButton(page, materialNames[i], px + i * 166, 37, 158);
                materialButtons[i] = button;
                button.Selected = config.Material == material;
                button.Click += delegate
                {
                    Glass.Material = config.Material = material;
                    foreach (var item in materialButtons) item.Selected = item == button;
                    RethemeAll(this);
                    ScheduleSave();
                };
            }

            MakeSection(page, UiText.Get("VURGU RENGİ"), px, 110);
            var accents = new[] { AccentTheme.Burgundy, AccentTheme.Orange, AccentTheme.Purple, AccentTheme.Cyan };
            var accentNames = new[] { UiText.Get("Bordo"), UiText.Get("Turuncu"), UiText.Get("Mor"), UiText.Get("Turkuaz") };
            accentButtons = new ModernButton[accents.Length];
            for (int i = 0; i < accents.Length; i++)
            {
                var accent = accents[i];
                var button = OptionButton(page, accentNames[i], px + i * 124, 142, 118);
                button.Sample = Theme.AccentColor(accent);
                accentButtons[i] = button;
                button.Selected = config.Accent == accent;
                button.Click += delegate
                {
                    Theme.ApplyAccent(accent);
                    config.Accent = accent;
                    slideIndicator.BackColor = Theme.AccentInk;
                    foreach (var item in accentButtons) item.Selected = item == button;
                    RethemeAll(this);
                    ScheduleSave();
                };
            }

            MakeSection(page, UiText.Get("UYGULAMA"), px, 248);
            var startup = AddToggle(page, UiText.Get("Windows ile başlat"), px, 292);
            startup.Left = CONTENT_W - px - startup.Width;
            startup.SetCheckedSilent(ReadStartup());
            startup.CheckedChanged += OnStartupToggle;
            var backgroundPulse = AddToggle(page, UiText.Get("Nabız efektini arka planda sürdür"), px, 352);
            backgroundPulse.Left = CONTENT_W - px - backgroundPulse.Width;
            backgroundPulse.Name = "BackgroundPulseToggle";
            backgroundPulse.SetCheckedSilent(config.BackgroundPulse);
            backgroundPulse.CheckedChanged += delegate
            {
                config.BackgroundPulse = backgroundPulse.Checked;
                OnEditorActivityChanged(this, EventArgs.Empty);
                ScheduleSave();
            };
            Description(page, UiText.Get("Yalnızca nabız efekti açıkken geçerli."), 389, 42).Font = sliderFont;
        }

        private void BuildShortcuts(Panel page, int px)
        {
            Dividers(page, 244);
            MakeSection(page, UiText.Get("GÖSTER / GİZLE KISAYOLU"), px, 5);
            hotkeyBox = new HotkeyBox
            {
                Ctrl = config.HkCtrl, Alt = config.HkAlt, Shift = config.HkShift, KeyValue = config.HkKey,
                Location = new Point(px, 42), AccessibleName = UiText.Get("Göster veya gizle kısayolu")
            };
            shortcutReadout.Text = hotkeyBox.ComboText();
            hotkeyBox.HotkeyChanged += OnHotkeyChanged;
            page.Controls.Add(hotkeyBox);
            hotkeyMessage = new Label
            {
                Font = sliderFont, ForeColor = Theme.TextDim,
                Text = UiText.Get("Ctrl, Alt veya Shift ile bir tuş; ya da tek başına bir F tuşu."),
                Location = new Point(px, 96), Size = new Size(490, 50)
            };
            page.Controls.Add(hotkeyMessage);

            var holdToggle = AddToggle(page, UiText.Get("Basılı tutarak göster"), px, 148);
            holdToggle.Name = "HoldVisibilityToggle";
            holdToggle.Left = CONTENT_W - px - holdToggle.Width;
            holdToggle.AccessibleName = UiText.Get("Gösterme kısayoluna basılı tutarak göster");
            holdToggle.SetCheckedSilent(config.HoldVisibility);
            holdToggle.CheckedChanged += delegate { SetHoldVisibility(holdToggle.Checked); ScheduleSave(); };
            Description(page, UiText.Get("Açıkken nişangâh yalnızca kısayolu basılı tuttuğunda görünür."), 185, 51).Font = sliderFont;
            MakeSection(page, UiText.Get("FAVORİLERİM"), px, 278);
            Description(page, UiText.Get("Kayıtlı profillerini Ctrl + Alt + 1, 2 veya 3 tuşlarına ata."), 317, 55);
            OptionButton(page, UiText.Get("Etiket ve Kısayol"), px, 383, 196, "tag").Click += delegate { EditProfileDetails(null); };
        }

        private void BuildSharing(Panel page, int px)
        {
            Dividers(page, 151, 340);
            MakeSection(page, UiText.Get("PAYLAŞIM KODU"), px, 5);
            shareOutBox = MakeTextBox(page, UiText.Get("Mevcut paylaşım kodu"), px, 46, 350);
            shareOutBox.ReadOnly = true;
            var copy = OptionButton(page, UiText.Get("Kopyala"), px + 360, 46, 130, "copy");
            var copyHint = Description(page, UiText.Get("Bu kod yalnızca geçerli nişangâh tasarımını içerir."), 98, 48);
            copyHint.Font = sliderFont;
            copy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(settings.ToShareCode());
                    copyHint.Text = UiText.Get("Kod panoya kopyalandı.");
                    copyHint.ForeColor = Glass.Success;
                }
                catch (ExternalException)
                {
                    copyHint.Text = UiText.Get("Pano kullanılıyor. Biraz sonra yeniden dene.");
                    copyHint.ForeColor = Glass.Warning;
                }
            };
            MakeSection(page, UiText.Get("KODU İÇE AKTAR"), px, 184);
            shareInBox = MakeTextBox(page, UiText.Get("İçe aktarılacak paylaşım kodu"), px, 226, 350, UiText.Get("Paylaşım kodunu buraya yapıştır"));
            shareInBox.MaxLength = 2049;
            var import = OptionButton(page, UiText.Get("İçe Aktar"), px + 360, 226, 130, "tray");
            import.Ghost = false;
            import.Click += OnImportCode;
            shareInBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                OnImportCode(sender, e);
            };

            shareMessage = new Label
            {
                Font = sliderFont, ForeColor = Theme.TextDim, Location = new Point(px, 279),
                Size = new Size(CONTENT_W - px * 2, 50)
            };
            page.Controls.Add(shareMessage);
            MakeSection(page, UiText.Get("VARSAYILAN TASARIM"), px, 374);
            Description(page, UiText.Get("Kayıtlı profillerin ve uygulama ayarların korunur."), 405, 44).Font = sliderFont;
            var reset = OptionButton(page, UiText.Get("Nişangâhı Sıfırla"), px, 449, 190, "undo");
            reset.Click += delegate
            {
                if (DarkMessage.Show(this, UiText.Get("Nişangâh varsayılan tasarıma dönsün mü?"), UiText.Get("Sıfırla"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    ApplySettingsObject(new VcrdbSettings());
            };
        }

        private void AddLanguageChoice(Panel page, int inset)
        {
            string caption = UiText.Get("Dil / Language");
            int x = CONTENT_W - inset - 116;
            MakeRowLabel(page, caption, x - 113, 21);
            var language = new StudioPicker
            {
                Name = "LanguagePicker", Location = new Point(x, 20), Width = 116, AccessibleName = caption
            };
            language.Items.AddRange(new object[] { "Türkçe", "English" });
            language.SelectedIndex = config.EnglishUi ? 1 : 0;
            language.SelectionChangeCommitted += delegate
            {
                bool english = language.SelectedIndex == 1;
                if (english == config.EnglishUi) return;
                config.EnglishUi = english;
                if (!ConfigManager.Save(config))
                {
                    config.EnglishUi = !english;
                    language.SelectedIndex = config.EnglishUi ? 1 : 0;
                    DarkMessage.Show(this, UiText.Get("Dil tercihi kaydedilemedi."), caption,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DarkMessage.Show(this, UiText.Get("Dil bir sonraki açılışta değişecek."), caption);
            };
            page.Controls.Add(language);
        }

        private TextBox MakeTextBox(Panel page, string name, int x, int y, int width, string hint = null)
        {
            var box = new StudioTextBox { AccessibleName = name, Hint = hint };
            new FieldFrame(page, box, new Rectangle(x, y, width, 36));
            return box;
        }

        private ModernButton OptionButton(Panel page, string title, int x, int y, int width, string glyph = null)
        {
            var button = new ModernButton
            {
                Text = title, Ghost = true, CornerRadius = 10, Glyph = glyph,
                Location = new Point(x, y), Size = new Size(width, 36)
            };
            page.Controls.Add(button);
            return button;
        }

        private void RethemeAll(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (Equals(c.Tag, "accent-text")) c.ForeColor = Theme.AccentInk;
                c.Invalidate();
                if (c.HasChildren) RethemeAll(c);
            }
        }

        private void OnHotkeyChanged(object s, EventArgs e)
        {
            hold.Stop();
            if (hotkeyRegistered && config.HkKey == hotkeyBox.KeyValue && config.HkCtrl == hotkeyBox.Ctrl &&
                config.HkAlt == hotkeyBox.Alt && config.HkShift == hotkeyBox.Shift) return;

            Keys previousKey = config.HkKey;
            bool previousCtrl = config.HkCtrl, previousAlt = config.HkAlt, previousShift = config.HkShift;
            bool previouslyRegistered = hotkeyRegistered;
            if (previouslyRegistered) UnregisterHotKey(Handle, HOTKEY_ID);
            config.HkCtrl = hotkeyBox.Ctrl;
            config.HkAlt = hotkeyBox.Alt;
            config.HkShift = hotkeyBox.Shift;
            config.HkKey = hotkeyBox.KeyValue;
            hotkeyRegistered = RegisterCurrentHotkey();
            if (hotkeyRegistered)
            {
                shortcutReadout.Text = hotkeyBox.ComboText();
                hotkeyMessage.Text = UiText.Get("Kısayol etkin.");
                hotkeyMessage.ForeColor = Glass.Success;
                SetNotice("");
                ScheduleSave();
                return;
            }
            hotkeyBox.KeyValue = config.HkKey = previousKey;
            hotkeyBox.Ctrl = config.HkCtrl = previousCtrl;
            hotkeyBox.Alt = config.HkAlt = previousAlt;
            hotkeyBox.Shift = config.HkShift = previousShift;
            hotkeyBox.Invalidate();
            hotkeyRegistered = previouslyRegistered && RegisterCurrentHotkey();
            ShowHotkeyFailure(UiText.Get(hotkeyRegistered
                ? "Kısayol kullanılamıyor. Önceki kısayol korundu."
                : "Kısayol kullanılamıyor. Başka bir kombinasyon dene."));
        }

        private const string StartupRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

        private static bool ReadStartup()
        {
            try
            {
                using (RegistryKey run = Registry.CurrentUser.OpenSubKey(StartupRegistryPath))
                    return run != null && String.Equals(run.GetValue("VCRDBCrosshair") as string,
                        "\"" + Application.ExecutablePath + "\"", StringComparison.OrdinalIgnoreCase);
            }
            catch (UnauthorizedAccessException) { return false; }
            catch (System.Security.SecurityException) { return false; }
            catch (IOException) { return false; }
        }

        private void OnStartupToggle(object s, EventArgs e)
        {
            ToggleSwitch toggle = (ToggleSwitch)s;
            try
            {
                using (RegistryKey run = Registry.CurrentUser.CreateSubKey(StartupRegistryPath))
                {
                    if (run == null) throw new IOException("Unable to open startup settings.");
                    if (toggle.Checked) run.SetValue("VCRDBCrosshair", "\"" + Application.ExecutablePath + "\"");
                    else if (ReadStartup()) run.DeleteValue("VCRDBCrosshair", false);
                }
                return;
            }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (IOException) { }
            toggle.SetCheckedSilent(ReadStartup());
            SetNotice(UiText.Get("Windows başlangıç ayarı değiştirilemedi."));
        }

        private void OnImportCode(object s, EventArgs e)
        {
            VcrdbSettings imported;
            if (!VcrdbSettings.TryFromShareCode(shareInBox.Text, out imported))
            {
                shareMessage.Text = UiText.Get("Kod geçersiz veya eksik. Paylaşım kodunun tamamını yapıştır.");
                shareMessage.ForeColor = Glass.Warning;
                shareInBox.Focus();
                shareInBox.SelectAll();
                return;
            }
            ApplySettingsObject(imported);
            shareInBox.Clear();
            shareMessage.Text = UiText.Get("Paylaşım kodu uygulandı.");
            shareMessage.ForeColor = Glass.Success;
        }

        // ----- Sayfa 5: Yardım -----
        private Panel BuildHelpPage()
        {
            Panel page = NewPage();
            int px = 28;
            MakeHeader(page, UiText.Get("Yardım"), px - 4, 19);
            MakeRowLabel(page, "F1", CONTENT_W - 60, 23).Font = Theme.DataFont;
            Dividers(page, 184, 307, 430);
            MakeSection(page, UiText.Get("NİŞANGÂH STÜDYOSU"), px, 85);
            Description(page, UiText.Get("Renk ve çizgileri düzenle. Önizlemede farklı zeminleri dene. Ekrandaki nişangâhı üst çubuktan açıp kapatabilirsin."), 114, 64);
            MakeSection(page, UiText.Get("PROFİLLER VE PAYLAŞIM"), px, 207);
            Description(page, UiText.Get("Tasarımını profil olarak kaydet. Bir arkadaşınla paylaşmak için Ayarlar bölümündeki kodu kopyala."), 236, 64);
            MakeSection(page, UiText.Get("OYUN PENCERESİ"), px, 330);
            Description(page, UiText.Get("Pencereli veya kenarlıksız mod kullan. Tepsiye gizlediğinde nişangâh açık kalır. Geri dönmek için tepsi simgesine çift tıkla."), 359, 68);
            MakeSection(page, UiText.Get("KLAVYE KISAYOLLARI"), px, 453);
            MakeRowLabel(page, UiText.Get("Geri Al") + "  /  " + UiText.Get("Yinele"), px, 485);
            MakeRowLabel(page, "Ctrl + Z    /    Ctrl + Y", px + 213, 485).Font = Theme.DataFont;
            MakeRowLabel(page, UiText.Get("Favoriler"), px, 521);
            MakeRowLabel(page, "Ctrl + Alt + 1 / 2 / 3", px + 213, 521).Font = Theme.DataFont;
            MakeRowLabel(page, UiText.Get("Profili Kaydet"), px, 557);
            MakeRowLabel(page, "Ctrl + S", px + 213, 557).Font = Theme.DataFont;
            MakeRowLabel(page, UiText.Get("Profil ara"), px, 593);
            MakeRowLabel(page, "Ctrl + F", px + 213, 593).Font = Theme.DataFont;
            return page;
        }

        // ---------- SAYFA GEÇİŞİ ----------
        private void SelectPage(int index, bool animate)
        {
            currentPage = index;
            if (index == 1 && galleryStale) RebuildGallery();
            for (int i = 0; i < navItems.Length; i++) navItems[i].Selected = (i == index);
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = (i == index);

            // paylaşım kodu güncelle
            if (index == 4 && shareOutBox != null) shareOutBox.Text = settings.ToShareCode();

            navTargetY = navItems[index].Top + (navItems[index].Height - slideIndicator.Height) / 2;
            animate = animate && Anim.AnimateUi;
            if (animate) navAnimTimer.Start();
            else
            {
                navAnimTimer.Stop();
                pageAnimTimer.Stop();
                slideIndicator.Top = navTargetY;
            }

            if (animate)
            {
                pages[index].Left = 22;
                pageAnimTimer.Start();
            }
            else pages[index].Left = 0;

            pages[index].BringToFront();
        }

        private void OnPageAnim(object s, EventArgs e)
        {
            Panel p = pages[currentPage];
            int d = 0 - p.Left;
            if (Math.Abs(d) <= 2) { p.Left = 0; pageAnimTimer.Stop(); }
            else p.Left = p.Left + (int)Math.Round(d * 0.35, MidpointRounding.AwayFromZero);
        }

        // ---------- ORTAK GÜNCELLEME ----------
        private void RefreshUIFromSettings()
        {
            isUpdatingUI = true;
            if (slOpacity != null) slOpacity.SetValueSilent(settings.Opacity);
            if (slOutThick != null) { slOutThick.SetValueSilent(settings.OutlineThick); slOutThick.Enabled = settings.OutlineShow; }
            if (slDotThick != null) slDotThick.SetValueSilent(settings.DotThick);
            if (slInLen != null) slInLen.SetValueSilent(settings.InLen);
            if (slInThick != null) slInThick.SetValueSilent(settings.InThick);
            if (slInOff != null) slInOff.SetValueSilent(settings.InOff);
            if (slOutLen != null) slOutLen.SetValueSilent(settings.OutLen);
            if (slOutThick2 != null) slOutThick2.SetValueSilent(settings.OutThick);
            if (slOutOff != null) slOutOff.SetValueSilent(settings.OutOff);
            if (slScale != null) slScale.SetValueSilent(settings.Scale);
            if (positionScaleSlider != null) positionScaleSlider.SetValueSilent(settings.Scale);
            if (slOffX != null) slOffX.SetValueSilent(settings.OffsetX);
            if (slOffY != null) slOffY.SetValueSilent(settings.OffsetY);
            UpdateMarkerButtons();
            if (roundedArms != null) roundedArms.SetCheckedSilent(settings.RoundedArms);
            if (doubleOutline != null) doubleOutline.SetCheckedSilent(settings.DoubleOutline);
            if (topLength != null) topLength.SetValueSilent(settings.TopLength);
            if (rightLength != null) rightLength.SetValueSilent(settings.RightLength);
            if (bottomLength != null) bottomLength.SetValueSilent(settings.BottomLength);
            if (leftLength != null) leftLength.SetValueSilent(settings.LeftLength);

            if (tgOutline != null) tgOutline.SetCheckedSilent(settings.OutlineShow);
            if (tgDot != null) tgDot.SetCheckedSilent(settings.DotShow);
            if (tgIn != null) tgIn.SetCheckedSilent(settings.InShow);
            if (tgOut != null) tgOut.SetCheckedSilent(settings.OutShow);
            if (tgTShape != null) tgTShape.SetCheckedSilent(settings.TShape);
            if (tgPulse != null) tgPulse.SetCheckedSilent(settings.Pulse);

            if (shareOutBox != null) shareOutBox.Text = settings.ToShareCode();
            spectrum.SyncColor(settings.Color);
            if (colorPreviewBar != null) colorPreviewBar.BackColor = settings.Color;
            if (colorMessage != null) colorMessage.Text = "";
            if (hexBox != null) hexBox.Text = "#" + (settings.Color.R.ToString("X2") + settings.Color.G.ToString("X2") + settings.Color.B.ToString("X2"));
            isUpdatingUI = false;

            if (overlay != null && !calibrating) overlay.UpdateSettings(EffectiveDesign);
            if (preview != null) preview.SetSettings(settings);
            UpdateReadout();
        }

        private void ApplySettingsObject(VcrdbSettings src)
        {
            if (settings.ToConfigString() == src.ToConfigString()) return;
            CommitHistory();
            settings.CopyFrom(src);
            MarkHistory();
            RefreshUIFromSettings();
            ScheduleSave();
        }

        // ayar değişince çağrılır
        private void Pushed()
        {
            MarkHistory();
            if (overlay != null && !calibrating) overlay.UpdateSettings(EffectiveDesign);
            if (preview != null) preview.SetSettings(settings);
            UpdateReadout();
            if (shareOutBox != null && currentPage == 4) shareOutBox.Text = settings.ToShareCode();
            ScheduleSave();
        }

        private void ScheduleSave()
        {
            dirty = true;
            if (saveTimer == null) return;
            saveTimer.Stop();
            if (!Visible || WindowState == FormWindowState.Minimized) PersistNow();
            else saveTimer.Start();
        }

        private void OnSaveTick(object s, EventArgs e)
        {
            saveTimer.Stop();
            PersistNow();
        }

        private void PersistNow()
        {
            CommitHistory();
            config.Settings = settings;
            if (!dirty) return;
            if (ConfigManager.Save(config)) dirty = false;
            else SetNotice(UiText.Get("Ayarlar kaydedilemedi. Uygulama veri klasörüne yazma iznini kontrol et."));
        }

        // ---------- HOTKEY ----------
        private bool RegisterCurrentHotkey()
        {
            uint mods = MOD_NOREPEAT;
            if (config.HkCtrl) mods |= MOD_CONTROL;
            if (config.HkAlt) mods |= MOD_ALT;
            if (config.HkShift) mods |= MOD_SHIFT;
            return RegisterHotKey(Handle, HOTKEY_ID, mods, (uint)config.HkKey);
        }

        private void ShowHotkeyFailure(string message)
        {
            if (!hotkeyRegistered) shortcutReadout.Text = UiText.Get("Kısayol kullanılamıyor");
            hotkeyMessage.Text = message;
            hotkeyMessage.ForeColor = Glass.Warning;
            SetNotice(message);
        }

        private void SetNotice(string message)
        {
            if (notice == null) return;
            notice.Text = message;
            notice.ForeColor = String.IsNullOrEmpty(message) ? Theme.TextDim : Glass.Warning;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = (int)m.WParam;
                if (id == HOTKEY_ID) { ApplyVisibilityShortcut(); return; }
                if (HandleFavoriteShortcut(id)) return;
            }
            base.WndProc(ref m);
        }

        private void ToggleCrosshair()
        {
            if (config.HoldVisibility)
            {
                SetNotice(UiText.Get("Basılı tutma açık. Gösterme kısayoluna basılı tut."));
                return;
            }
            SetCrosshairVisible(!crosshairVisible);
        }

        private void OnStatusToggle(object s, EventArgs e) { ToggleCrosshair(); }

        // ---------- TEPSİ ----------
        private void BuildTray()
        {
            trayIcon = new NotifyIcon();
            trayIcon.Text = "Starlit Crosshair";
            trayIcon.Icon = appIcon ?? SystemIcons.Application;
            trayIcon.DoubleClick += delegate (object s, EventArgs e) { ShowFromTray(); };
            RebuildTrayMenu();
        }

        private void RebuildTrayMenu()
        {
            var menu = new DarkMenu();
            menu.Add(UiText.Get("Ayarları Aç"), delegate { ShowFromTray(); });
            overlayMenuItem = menu.Add("", OnStatusToggle);
            UpdateOverlayMenuText();
            string activeTitle = activeGameMenu == null || !activeGameMenu.Available ? null : activeGameMenu.Text;
            activeGameMenu = menu.Add(activeTitle ?? "", null);
            activeGameMenu.Enabled = false;
            activeGameMenu.Available = activeTitle != null;

            var profilesItem = new ToolStripMenuItem(UiText.Get("Profiller"));
            profilesItem.DropDown = new DarkMenu();
            List<string> profiles = ConfigManager.ListProfiles();
            if (profiles.Count == 0) profilesItem.DropDownItems.Add(new ToolStripMenuItem(UiText.Get("(boş)")) { Enabled = false });
            else foreach (string pn in profiles)
            {
                string nameCopy = pn;
                profilesItem.DropDownItems.Add(pn, null, delegate
                {
                    VcrdbSettings ps = ConfigManager.LoadProfile(nameCopy);
                    if (ps != null) ApplySettingsObject(ps);
                });
            }
            menu.Items.Add(profilesItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Add(UiText.Get("Çıkış"), delegate { Application.Exit(); });
            ContextMenuStrip previous = trayIcon.ContextMenuStrip;
            trayIcon.ContextMenuStrip = menu;
            if (previous != null) previous.Dispose();
        }

        private void UpdateOverlayMenuText()
        {
            if (overlayMenuItem == null) return;
            overlayMenuItem.Enabled = !config.HoldVisibility;
            overlayMenuItem.Text = config.HoldVisibility ? UiText.Get("Nişangâh: Basılı Tut") :
                crosshairVisible ? UiText.Get("Nişangâhı Gizle") : UiText.Get("Nişangâhı Göster");
        }

        private void ShowFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.BringToFront();
            this.Activate();
        }
    }

}
