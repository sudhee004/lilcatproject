using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

internal sealed class Chatter : IDisposable
{
    private const int Tail = 10;
    private const int PaddingX = 15;
    private const int PaddingY = 8;
    private readonly Layer bubble = new Layer();
    private readonly Font font = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly StringFormat format = new StringFormat {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        Trimming = StringTrimming.EllipsisWord,
        FormatFlags = StringFormatFlags.LineLimit
    };
    private string text;
    private double expires;
    private Action onClick;
    private Size measuredFor;
    private bool above;
    private int tailX;

    internal Chatter()
    {
        bubble.Text = "Mochi says";
        bubble.MouseClick += delegate(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            Action action = onClick;
            Hide();
            if (action != null) action();
        };
    }

    internal bool Showing { get { return bubble.Visible; } }

    internal void Say(string words, Rectangle cat, Rectangle area, double now,
                      double duration, Action click = null)
    {
        if (string.IsNullOrWhiteSpace(words) || duration <= 0) {
            Hide();
            return;
        }
        text = words;
        expires = now + duration;
        onClick = click;
        measuredFor = Size.Empty;
        Tick(cat, area, now);
    }

    internal void Tick(Rectangle cat, Rectangle area, double now)
    {
        if (text == null) return;
        if (now >= expires || area.Width < 64 || area.Height < 48) {
            Hide();
            return;
        }
        bool redraw = measuredFor != area.Size;
        if (redraw) {
            int maxWidth = Math.Min(area.Width, 238);
            using (var sample = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(sample)) {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                var room = new SizeF(maxWidth - 2 * PaddingX, area.Height - 2 * PaddingY - Tail);
                SizeF label = g.MeasureString(text, font, room, format);
                bubble.Size = new Size(
                    Math.Min(maxWidth, Math.Max(64, (int)Math.Ceiling(label.Width) + 2 * PaddingX + 2)),
                    Math.Min(area.Height, Math.Max(48, (int)Math.Ceiling(label.Height) + 2 * PaddingY + Tail)));
            }
            measuredFor = area.Size;
        }

        int center = cat.Left + cat.Width / 2;
        int left = Math.Max(area.Left, Math.Min(center - bubble.Width / 2, area.Right - bubble.Width));
        int tip = Math.Max(26, Math.Min(center - left, bubble.Width - 26));
        bool fitsAbove = cat.Top - area.Top >= bubble.Height;
        int top = fitsAbove ? cat.Top - bubble.Height : cat.Bottom;
        top = Math.Max(area.Top, Math.Min(top, area.Bottom - bubble.Height));
        if (bubble.Left != left || bubble.Top != top) bubble.Location = new Point(left, top);

        // Moving the window normally reuses its existing layered bitmap.
        if (redraw || above != fitsAbove || tailX != tip) {
            above = fitsAbove;
            tailX = tip;
            bubble.PaintFrame(Render(), false);
        }
        if (!bubble.Visible) bubble.Show();
    }

    private byte[] Render()
    {
        int width = bubble.Width, height = bubble.Height;
        int top = above ? 2 : Tail + 2;
        int bottom = top + height - Tail - 4;
        const int diameter = 28;
        using (var image = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(image))
        using (var path = new GraphicsPath())
        using (var ink = new SolidBrush(Color.FromArgb(44, 34, 47)))
        using (var cream = new SolidBrush(Color.FromArgb(255, 249, 235)))
        using (var outline = new Pen(ink, 2.2f) { LineJoin = LineJoin.Round })
        using (var stream = new MemoryStream()) {
            path.AddArc(2, top, diameter, diameter, 180, 90);
            if (!above) {
                path.AddLine(tailX - 8, top, tailX, 2);
                path.AddLine(tailX, 2, tailX + 8, top);
            }
            path.AddArc(width - 2 - diameter, top, diameter, diameter, 270, 90);
            path.AddArc(width - 2 - diameter, bottom - diameter, diameter, diameter, 0, 90);
            if (above) {
                path.AddLine(tailX + 8, bottom, tailX, height - 2);
                path.AddLine(tailX, height - 2, tailX - 8, bottom);
            }
            path.AddArc(2, bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.FillPath(cream, path);
            g.DrawPath(outline, path);
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.DrawString(text, font, ink, new RectangleF(PaddingX, top, width - 2 * PaddingX, bottom - top), format);
            image.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
    }

    internal void Hide()
    {
        text = null;
        onClick = null;
        bubble.Hide();
    }

    public void Dispose()
    {
        onClick = null;
        text = null;
        bubble.Dispose();
        font.Dispose();
        format.Dispose();
    }
}
