using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NativeVcrdbCrosshair
{
    public enum GlassMaterial { Gloss, Quiet, Technical }

    internal static class Glass
    {
        internal static GlassMaterial Material = GlassMaterial.Gloss;
        internal static readonly Color Success = Color.FromArgb(219, 168, 194);
        internal static readonly Color Warning = Color.FromArgb(255, 193, 146);

        internal static void Button(Graphics g, Rectangle r, int radius, bool primary, bool selected,
            float hover, bool pressed, bool enabled, string name)
        {
            bool rose = Theme.Current == AccentTheme.Burgundy;
            bool caption = name == "WindowClose" || name == "WindowMinimize";
            if (r.Width < 3 || r.Height < 3 || (caption && hover == 0 && !pressed)) return;
            var smooth = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Draw.RoundRect(r.X, r.Y, r.Width-1, r.Height-1, radius))
            {
                Color border;
                if (primary)
                {
                    Color a = rose ? Color.FromArgb(255, 211, 224) : Anim.LerpColor(Theme.Accent, Color.White, .47f);
                    Color b = rose ? Color.FromArgb(231, 160, 185) : Theme.Accent;
                    Color light = rose ? Color.FromArgb(255, 225, 234) : Anim.LerpColor(a, Color.White, .3f);
                    a = Anim.LerpColor(a, light, hover);
                    b = Anim.LerpColor(b, light, hover);
                    if (pressed) a = b = Theme.AccentPressed;
                    if (Material != GlassMaterial.Gloss) a = b;
                    using (var fill = new LinearGradientBrush(r, a, b, 45f)) g.FillPath(fill, path);
                    border = rose ? Color.FromArgb(233, 167, 189) : Theme.Accent;
                }
                else
                {
                    float t = pressed ? 1f : hover;
                    var baseTint = rose ? Color.FromArgb(89, 42, 64) : Theme.Accent;
                    var highlight = rose ? Color.FromArgb(129, 53, 82) : Theme.Accent;
                    var tint = Anim.LerpColor(baseTint, highlight, t);
                    int alpha = rose ? (int)(51+23*t) : (int)(11+18*t);
                    if (selected)
                    {
                        tint = rose ? Color.FromArgb(172, 66, 101) : Theme.Accent;
                        alpha = (rose ? 78 : 36) + (int)(21*t);
                    }
                    if (caption)
                    {
                        tint = name == "WindowClose" ? Color.FromArgb(158, 73, 107) : Theme.Accent;
                        alpha = (int)((name == "WindowClose" ? 255 : 53)*t);
                    }
                    if (pressed && !caption) alpha += 31;
                    using (var fill = new SolidBrush(Color.FromArgb(enabled ? alpha : 12, tint))) g.FillPath(fill, path);
                    border = Color.FromArgb(!enabled ? 24 : caption ? 0 : selected ? 166 : (int)(56+66*t),
                        selected || !rose ? Theme.Accent : Anim.LerpColor(Color.FromArgb(210,116,146), Color.FromArgb(236,145,175), t));
                }
                if (border.A > 0)
                    using (var pen = new Pen(border)) g.DrawPath(pen, path);
            }
            g.SmoothingMode = smooth;
        }

        internal static void SegmentTrack(Graphics g, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Draw.RoundRect(r.X, r.Y, r.Width-1, r.Height-1, Material == GlassMaterial.Technical ? 5 : 10))
            using (var fill = new SolidBrush(Anim.LerpColor(Theme.Bg, Theme.Accent, .052f)))
            using (var edge = new Pen(Color.FromArgb(56, Theme.Accent)))
            {
                g.FillPath(fill, path);
                g.DrawPath(edge, path);
            }
        }

        internal static void Segment(Graphics g, Rectangle r, bool selected, float hover)
        {
            if (!selected && hover <= 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool rose = Theme.Current == AccentTheme.Burgundy;
            var tint = rose && selected ? Color.FromArgb(172, 66, 101) : Theme.Accent;
            int alpha = selected ? (rose ? 103 : 48) : 0;
            using (var path = Draw.RoundRect(r.X, r.Y, r.Width-1, r.Height-1, Material == GlassMaterial.Technical ? 4 : 7))
            using (var fill = new SolidBrush(Color.FromArgb(alpha + (int)(23*hover), tint)))
                g.FillPath(fill, path);
        }

        internal static void Card(Graphics g, Rectangle bounds, int radius, Color fill, bool active)
        {
            if (bounds.Width < 2 || bounds.Height < 2) return;
            var previous = g.SmoothingMode;
            if (Material == GlassMaterial.Technical) radius = Math.Min(radius, 5);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bounds.Width--;
            bounds.Height--;
            using (var path = Draw.RoundRect(bounds.X, bounds.Y, bounds.Width, bounds.Height, radius))
            {
                if (Material == GlassMaterial.Gloss)
                {
                    using (var shade = new LinearGradientBrush(bounds, Anim.LerpColor(fill, Color.White, 0.055f), fill, 90f))
                        g.FillPath(shade, path);
                }
                else using (var shade = new SolidBrush(fill)) g.FillPath(shade, path);
                Color edge = active ? Anim.LerpColor(fill, Theme.Accent, 0.66f) : Anim.LerpColor(fill, Theme.Border, 0.60f);
                using (var pen = new Pen(edge)) g.DrawPath(pen, path);
            }
            g.SmoothingMode = previous;
        }

        internal static void FocusRing(Graphics g, Rectangle frame, int radius = 8)
        {
            frame.Inflate(-2, -2);
            if (frame.Width < 2 || frame.Height < 2) return;
            using (var pen = new Pen(Theme.Text, 1.5f) { DashStyle = DashStyle.Dash })
            using (var path = Draw.RoundRect(frame.X, frame.Y, frame.Width - 1, frame.Height - 1, Math.Max(2, radius - 2)))
                g.DrawPath(pen, path);
        }
    }

    public abstract class GlassControl : Control
    {
        protected GlassControl()
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = true;
        }

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new StudioAccessibleObject(this);
        }

        private sealed class StudioAccessibleObject : ControlAccessibleObject
        {
            private readonly GlassControl control;
            internal StudioAccessibleObject(GlassControl control) : base(control) { this.control = control; }

            public override string Name
            {
                get { return control.AccessibleName ?? control.Text; }
                set { control.AccessibleName = value; }
            }

            public override string Value
            {
                get
                {
                    var slider = control as ModernSlider;
                    if (slider != null) return slider.Value + slider.Suffix;
                    var tabs = control as TabStrip;
                    if (tabs != null) return tabs.SelectedTitle;
                    return base.Value;
                }
            }

            public override AccessibleStates State
            {
                get
                {
                    var toggle = control as ToggleSwitch;
                    var status = control as StatusPill;
                    var button = control as ModernButton;
                    var nav = control as NavItem;
                    if ((toggle != null && toggle.Checked) || (status != null && status.On)) return base.State | AccessibleStates.Checked;
                    if (button != null && button.Selected) return base.State | AccessibleStates.Pressed;
                    if (nav != null && nav.Selected) return base.State | AccessibleStates.Selected;
                    return base.State;
                }
            }

            public override void DoDefaultAction()
            {
                if (control.Enabled && control.Visible) control.OnClick(EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Focus();
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Enter || base.IsInputKey(keyData); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyData == Keys.Space || e.KeyData == Keys.Enter) e.SuppressKeyPress = true;
            base.OnKeyDown(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyData == Keys.Space || e.KeyData == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyUp(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected virtual int FocusRadius { get { return 8; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Focused && ShowFocusCues) Glass.FocusRing(e.Graphics, ClientRectangle, FocusRadius);
        }
    }
    internal sealed class ColorSwatch : GlassControl
    {
        private readonly Color color;

        internal ColorSwatch(Color color)
        {
            this.color = color;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = UiText.Get("Renk #") + (color.ToArgb() & 0xFFFFFF).ToString("X6");
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = Draw.RoundRect(1, 1, Width - 3, Height - 3, 7))
            using (var fill = new SolidBrush(color))
            using (var rim = new Pen(Theme.Border))
            {
                e.Graphics.FillPath(fill, shape);
                e.Graphics.DrawPath(rim, shape);
            }
            if (Focused)
            {
                using (var outer = Draw.RoundRect(2, 2, Width - 5, Height - 5, 3))
                using (var inner = Draw.RoundRect(3, 3, Width - 7, Height - 7, 2))
                using (var shadow = new Pen(Color.Black))
                using (var highlight = new Pen(Color.White))
                {
                    e.Graphics.DrawPath(shadow, outer);
                    e.Graphics.DrawPath(highlight, inner);
                }
            }
            base.OnPaint(e);
        }
    }
}