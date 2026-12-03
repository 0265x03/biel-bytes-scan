using System.Drawing.Drawing2D;
namespace BielBytesScan;

internal static class Theme
{
    public static readonly Color Black = Color.Black;
    public static readonly Color Red = Color.FromArgb(245, 245, 245);
    public static readonly Color RedGlow = Color.FromArgb(80, 255, 255, 255);
    public static readonly Color Blue = Color.FromArgb(190, 205, 215, 230);
    public static readonly Color Progress = Color.FromArgb(155, 160, 170);
}

internal sealed class ScanVisual : Control
{
    private readonly System.Windows.Forms.Timer animation = new() { Interval = 30 };
    private float lensPulse;
    public int Progress { get; set; }
    public bool Completed { get; set; }
    public string FinalText { get; set; } = "SCAN COMPLETED";

    public ScanVisual()
    {
        DoubleBuffered = true;
        BackColor = Theme.Black;
        Dock = DockStyle.Fill;
        animation.Tick += (_, _) => { lensPulse += 0.12f; Invalidate(); };
        animation.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) animation.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Black);

        float scale = Math.Min(ClientSize.Width / 900f, ClientSize.Height / 460f);
        scale = Math.Max(0.55f, scale);
        float center = ClientSize.Width / 2f;
        float eyeY = ClientSize.Height * (Completed ? 0.42f : 0.34f);
        DrawEyes(g, center, eyeY, scale);

        using var font = new Font("Consolas", Math.Max(13, 22 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.White);
        string label = Completed ? FinalText : "VERIFICANDO MEMÓRIA...";
        SizeF textSize = g.MeasureString(label, font);
        float labelY = Completed ? ClientSize.Height * 0.68f : ClientSize.Height * 0.57f;
        g.DrawString(label, font, brush, center - textSize.Width / 2f, labelY);

        if (!Completed) DrawProgress(g, center, scale, labelY + 58 * scale);
    }

    private static void DrawEyes(Graphics g, float center, float y, float scale)
    {
        PointF[] left =
        {
            new(center - 170*scale, y - 45*scale), new(center - 122*scale, y - 25*scale),
            new(center - 91*scale, y - 4*scale), new(center - 48*scale, y + 8*scale),
            new(center - 34*scale, y + 28*scale), new(center - 92*scale, y + 23*scale),
            new(center - 124*scale, y + 10*scale), new(center - 144*scale, y - 15*scale)
        };
        PointF[] right = left.Select(p => new PointF(center * 2 - p.X, p.Y)).Reverse().ToArray();
        using var glow = new SolidBrush(Color.FromArgb(35, 255, 255, 255));
        using var white = new SolidBrush(Color.White);
        using var pathGlow = new GraphicsPath();
        pathGlow.AddPolygon(left); pathGlow.AddPolygon(right);
        using (var matrix = new Matrix()) { matrix.Scale(1.08f, 1.25f); matrix.Translate(-center * .08f, -y * .25f, MatrixOrder.Append); pathGlow.Transform(matrix); }
        g.FillPath(glow, pathGlow);
        g.FillPolygon(white, left);
        g.FillPolygon(white, right);
    }

    private void DrawProgress(Graphics g, float center, float scale, float y)
    {
        float width = Math.Min(ClientSize.Width * 0.76f, 1220 * scale);
        float height = 20 * scale;
        float x = center - width / 2f;
        var rect = new RectangleF(x, y, width, height);
        using var border = new Pen(Color.FromArgb(130, 155, 160, 170), 1.2f);
        using var empty = new SolidBrush(Color.FromArgb(22, 24, 28));
        using var fill = new LinearGradientBrush(rect, Color.FromArgb(105, 110, 120), Color.FromArgb(205, 210, 218), 0f);
        using var glow = new Pen(Color.FromArgb(45, 210, 215, 225), 10 * scale);
        g.FillRectangle(empty, rect);
        g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);

        float ratio = Math.Clamp(Progress, 0, 99) / 100f;
        float fillWidth = Math.Max(0, width * ratio);
        if (fillWidth > 0)
        {
            var filled = new RectangleF(x, y, fillWidth, height);
            g.DrawLine(glow, x, y + height / 2, x + fillWidth, y + height / 2);
            g.FillRectangle(fill, filled);
        }

        float lensX = x + Math.Clamp(Progress, 2, 98) / 100f * width;
        float lensY = y + height / 2f;
        float radius = 12 * scale + (float)Math.Sin(lensPulse) * 1.1f * scale;
        using var lensGlow = new Pen(Color.FromArgb(45, 180, 195, 220), 7 * scale);
        using var lens = new Pen(Theme.Blue, 2.2f * scale);
        using var handle = new Pen(Theme.Blue, 3.2f * scale);
        g.DrawEllipse(lensGlow, lensX - radius, lensY - radius, radius * 2, radius * 2);
        g.DrawEllipse(lens, lensX - radius, lensY - radius, radius * 2, radius * 2);
        g.DrawLine(handle, lensX + radius * .68f, lensY + radius * .68f, lensX + radius * 2.0f, lensY + radius * 2.0f);
    }
}