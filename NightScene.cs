using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace NativeVcrdbCrosshair
{
    // Draw once into PreviewPanel's cached background. Every profile sees the same scene.
    internal static class NightScene
    {
        internal const int Mode = 6;

        internal static void Paint(Graphics g, Rectangle area)
        {
            var state = g.Save();
            g.ScaleTransform(area.Width / 440f, area.Height / 400f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var random = new Random(119);
            using (var sky = new LinearGradientBrush(new Rectangle(0, -1, 440, 305), Color.Black, Color.White, 90f))
            {
                sky.InterpolationColors = new ColorBlend
                {
                    Positions = new[] { 0f, .38f, .68f, .87f, 1f },
                    Colors = new[] { Rgb(0x22152f), Rgb(0x552848), Rgb(0xab5678), Rgb(0xff9c98), Rgb(0xffc99e) }
                };
                g.FillRectangle(sky, 0, 0, 440, 305);
            }
            Optics.Glow(g, new Rectangle(-155, 35, 430, 230), Rgb(0xad69ab), 106);
            Optics.Glow(g, new Rectangle(200, -70, 355, 287), Rgb(0xa84f9c), 78);
            using (var dust = new SolidBrush(Color.White))
            {
                for (int i = 0; i < 570; i++)
                {
                    int x = random.Next(440), y = random.Next(228);
                    int a = random.Next(60, 250) * (245-y) / 245;
                    float d = random.Next(5, 16) / 10f;
                    dust.Color = Color.FromArgb(a, Color.White);
                    g.FillEllipse(dust, x, y, d, d);
                    if (i % 32 == 0)
                    {
                        g.FillRectangle(dust, x-2, y, 5, 1);
                        g.FillRectangle(dust, x, y-2, 1, 5);
                    }
                }
            }
            Optics.Glow(g, new Rectangle(239, -14, 177, 177), Rgb(0xffd3e3), 102);
            using (var moon = new GraphicsPath())
            {
                moon.AddArc(308, 55, 40, 40, 18, 232);
                moon.AddBezier(321, 56, 311, 73, 331, 89, 347, 81);
                g.FillPath(Brushes.AliceBlue, moon);
            }
            using (var trail = new LinearGradientBrush(new Point(82, 101), new Point(139, 75),
                Color.FromArgb(218, Color.White), Color.Transparent))
            using (var pen = new Pen(trail, 1.25f)) g.DrawLine(pen, 82, 101, 139, 75);

            // Angular silhouettes are broken up with small, seeded variations on the ridges.
            Ridge(g, random, 0xb36c8e, 0, 173,154,175,201,218,231,238,222,209,174,193,144,154);
            Ridge(g, random, 0x884d76, 0, 197,179,165,208,220,238,247,243,225,224,170,182,146);
            Ridge(g, random, 0x663b60, 0, 180,203,187,217,240,231,254,238,233,208,214,193,188);
            Ridge(g, random, 0x4c2f51, 9, 200,209,228,235,251,264,269,255,250,239,220,206,176);
            Ridge(g, random, 0x352039, 18, 223,242,248,264,269,278,292,285,269,266,239,230,202);
            using (var water = new LinearGradientBrush(new Rectangle(0, 280, 440, 120), Rgb(0xdda2b3), Rgb(0x301c40), 90f))
                g.FillRectangle(water, 0, 281, 440, 119);
            using (var ripples = new Pen(Color.White))
            {
                for (int i=0; i<480; i++)
                {
                    int x = random.Next(440), y = random.Next(282,400);
                    ripples.Color = Color.FromArgb(random.Next(8,62), i%3 == 0 ? Color.White : Rgb(0x583356));
                    g.DrawLine(ripples,x,y,x+random.Next(3,48),y);
                }
            }
            Ridge(g, random, 0x25182f, 39, 238,257,277,295,313,365,434,441,353,310,288,268,230);
            Ridge(g, random, 0x191225, 83, 262,295,318,350,399,432,491,450,390,369,344,302,256);
            g.Restore(state);
        }

        private static Color Rgb(int value) { return Color.FromArgb(value | unchecked((int)0xff000000)); }

        private static void Ridge(Graphics g, Random random, int color, int trees, params int[] levels)
        {
            var line = new PointF[223];
            using (var fill = new SolidBrush(Rgb(color)))
            {
                for (int i = 0; i <= 220; i++)
                {
                    float at = i * (levels.Length - 1) / 220f;
                    int j = Math.Min(levels.Length - 2, (int)at);
                    float y = levels[j] + (levels[j+1]-levels[j]) * (at-j) + random.Next(-2,3);
                    line[i] = new PointF(i*2,y);
                    if (trees == 0 || y > 410 || random.Next(3) != 0) continue;
                    float h = (float)(random.NextDouble() * trees * (0.2 + Math.Abs(i-110)/110.0));
                    float x = i*2;
                    g.FillRectangle(fill, x-h*.015f,y-h,h*.03f, h+3);
                    for (int k=0; k<6; k++)
                    {
                        float w = h * (k+4) * 0.018f;
                        float bottom = y - h * (5-k) * .15f + 2;
                        g.FillPolygon(fill, new[] { new PointF(x, bottom-h*.32f),new PointF(x-w,bottom),
                            new PointF(x,bottom-w*.25f), new PointF(x+w,bottom) });
                    }
                }
                line[221] = new PointF(440,520);
                line[222] = new PointF(0,520);
                g.FillPolygon(fill, line);
            }
        }
    }
}
