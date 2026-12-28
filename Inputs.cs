using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NativeVcrdbCrosshair
{
    // The actual edit, list and combo windows retain WinForms keyboard and accessibility behavior.
    internal static class FieldStyle
    {
        internal const TextFormatFlags Label = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        internal static void DrawFrame(Graphics g, Rectangle bounds, bool focus, bool hover)
        {
            int radius = Glass.Material == GlassMaterial.Technical ? 5 : 9;
            var smooth = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var edge = focus ? Theme.Accent : Anim.LerpColor(Theme.Track, Theme.TextDim, hover ? 0.49f : 0.21f);
            using (var path = Draw.RoundRect(1, 1, bounds.Width - 3, bounds.Height - 3, radius))
            using (var brush = new SolidBrush(Theme.BgPanelAlt))
            using (var pen = new Pen(edge, focus ? 1.8f : 1f))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            g.SmoothingMode = smooth;
        }

        internal static void Row(DrawItemEventArgs e, string title, int inset)
        {
            bool selected = (e.State & DrawItemState.Selected) != 0;
            var fill = selected ? Anim.LerpColor(Theme.BgPanelAlt, Theme.Accent, 0.19f) : Theme.BgPanelAlt;
            var r = e.Bounds;
            using (var brush = new SolidBrush(fill)) e.Graphics.FillRectangle(brush, r);
            if (selected)
                using (var bar = new SolidBrush(Theme.Accent)) e.Graphics.FillRectangle(bar, r.Left, r.Top + 3, 3, r.Height - 6);
            TextRenderer.DrawText(e.Graphics, title, e.Font,
                new Rectangle(r.Left + inset, r.Top, r.Width - inset - 7, r.Height), Theme.Text, Label);
        }
    }

    internal sealed class StudioPicker : ComboBox
    {
        private bool hover;

        internal StudioPicker()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            BackColor = Theme.BgPanelAlt;
            ForeColor = Theme.Text;
            Font = Theme.BodyFont;
            if (SystemInformation.HighContrast) return;
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 30;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            Theme.DarkScrollbars(this);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            FieldStyle.Row(e, GetItemText(Items[e.Index]), 12);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent == null ? Theme.Bg : Parent.BackColor);
            bool open = DroppedDown;
            FieldStyle.DrawFrame(g, ClientRectangle, Focused || open, hover);
            TextRenderer.DrawText(g, GetItemText(SelectedItem), Font,
                new Rectangle(13, 0, Width - 47, Height), Enabled ? Theme.Text : Theme.TextDim, FieldStyle.Label);
            float x = Width - 18, y = Height / 2f;
            float dy = open ? -2.2f : 2.2f;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(hover || Focused || open ? Theme.Accent : Theme.TextDim, 1.7f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[] {new PointF(x - 4.5f, y - dy), new PointF(x, y + dy), new PointF(x + 4.5f, y - dy)});
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnDropDown(EventArgs e) { base.OnDropDown(e); Invalidate(); }
        protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
    }

    internal sealed class FieldFrame : Panel
    {
        private readonly Control field;
        private bool hover;

        internal FieldFrame(Control parent, Control child, Rectangle bounds)
        {
            field = child;
            Bounds = bounds;
            DoubleBuffered = true;
            TabStop = false;
            BackColor = parent.BackColor;
            var edit = child as TextBox;
            if (edit != null)
            {
                edit.BorderStyle = BorderStyle.None;
                edit.SetBounds(12, (Height - edit.Height) / 2, Width - 24, edit.Height);
                Cursor = Cursors.IBeam;
            }
            else
            {
                var list = (ListBox)child;
                list.IntegralHeight = false;
                list.BorderStyle = BorderStyle.None;
                list.SetBounds(7, 7, Width - 14, Height - 14);
                Theme.DarkScrollbars(list);
            }
            child.GotFocus += delegate { Invalidate(); };
            child.LostFocus += delegate { Invalidate(); };
            child.MouseEnter += delegate { SetHover(true); };
            child.MouseLeave += delegate { SetHover(false); };
            Controls.Add(child);
            parent.Controls.Add(this);
        }

        private void SetHover(bool value) { hover = value; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { SetHover(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { SetHover(false); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { field.Focus(); base.OnMouseDown(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            FieldStyle.DrawFrame(e.Graphics, ClientRectangle, field.Focused, hover);
        }
    }

    internal sealed class StudioTextBox : TextBox
    {
        internal string Hint;

        internal StudioTextBox()
        {
            BorderStyle = BorderStyle.None;
            BackColor = Theme.BgPanelAlt;
            ForeColor = Theme.Text;
            Font = Theme.BodyFont;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        // Draw the empty hint with sufficient contrast, without inserting placeholder text into the edit.
        protected override void WndProc(ref Message m)
        {
            const int PaintMessage = 15, PrintMessage = 0x317, PrintClient = 0x318;
            base.WndProc(ref m);
            if (m.Msg != PaintMessage && m.Msg != PrintMessage && m.Msg != PrintClient) return;
            if (String.IsNullOrEmpty(Hint) || Focused || TextLength > 0 || !IsHandleCreated) return;
            using (var g = m.WParam == IntPtr.Zero ? Graphics.FromHwnd(Handle) : Graphics.FromHdc(m.WParam))
                TextRenderer.DrawText(g, Hint, Font, ClientRectangle, Theme.TextDim, FieldStyle.Label);
        }
    }

    internal sealed class StudioChecks : CheckedListBox
    {
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (SystemInformation.HighContrast) { base.OnDrawItem(e); return; }
            if (e.Index < 0 || e.Index >= Items.Count) return;
            FieldStyle.Row(e, GetItemText(Items[e.Index]), 31);
            bool check = GetItemChecked(e.Index);
            int x = e.Bounds.Left + 9, y = e.Bounds.Top + (e.Bounds.Height - 14) / 2;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Draw.RoundRect(x, y, 14, 14, 4))
            using (var pen = new Pen(check ? Theme.Accent : Theme.TextDim))
            {
                if (check)
                {
                    using (var fill = new SolidBrush(Theme.Accent)) g.FillPath(fill, path);
                    using (var tick = new Pen(Theme.Bg, 1.8f))
                        g.DrawLines(tick, new[] { new Point(x+3, y+7), new Point(x+6, y+10), new Point(x+11, y+4) });
                }
                g.DrawPath(pen, path);
            }
        }
    }
}
