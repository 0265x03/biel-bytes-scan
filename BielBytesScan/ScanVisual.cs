using System.Drawing.Drawing2D;

namespace BielBytesScan;

public sealed class ScanVisual : Control
{
    private readonly System.Windows.Forms.Timer animation = new() { Interval = 30 };
    private float sweep;
    public int Progress { get; set; }
    public bool Completed { get; set; }
    public string FinalText { get; set; } = "SCAN COMPLETED";

    public ScanVisual()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Black;
        DoubleBuffered = true;
        ResizeRedraw = true;
        animation.Tick += (_, _) =>
        {
            sweep += 0.012f;
            if (sweep > 1f) sweep = 0f;
            if (!Completed) Invalidate();
        };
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
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Black);

        float scale = Math.Min(ClientSize.Width / 1648f, ClientSize.Height / 910f);
        if (scale <= 0) scale = 1;
        float cx = ClientSize.Width / 2f;
        float top = ClientSize.Height * 0.12f;
        DrawEyes(g, cx, top, scale);

        if (Completed)
        {
            DrawCenteredText(g, FinalText, new Font("Arial", Math.Max(18, 43 * scale), FontStyle.Bold, GraphicsUnit.Pixel),
                Color.FromArgb(245, 20, 25), ClientSize.Height * 0.79f, 14 * scale);
            return;
        }

        DrawCenteredText(g, "VERIFICANDO MEMÓRIA....",
            new Font("Arial", Math.Max(18, 38 * scale), FontStyle.Bold, GraphicsUnit.Pixel),
            Color.FromArgb(245, 25, 30), ClientSize.Height * 0.48f, 13 * scale);

        float barWidth = ClientSize.Width * 0.74f;
        float barHeight = Math.Max(13, 37 * scale);
        float barX = (ClientSize.Width - barWidth) / 2f;
        float barY = ClientSize.Height * 0.64f;
        using (var border = new Pen(Color.FromArgb(100, 170, 175, 190), Math.Max(1, 1.5f * scale)))
            g.DrawRoundedRectangle(border, barX, barY, barWidth, barHeight, 7 * scale);

        float fillWidth = Math.Max(0, (barWidth - 4 * scale) * Math.Clamp(Progress, 0, 99) / 100f);
        using (var brush = new LinearGradientBrush(new RectangleF(barX + 2 * scale, barY + 2 * scale,
            Math.Max(1, fillWidth), barHeight - 4 * scale), Color.Red, Color.FromArgb(130, 0, 0), 0f))
            g.FillRectangle(brush, barX + 2 * scale, barY + 2 * scale, fillWidth, barHeight - 4 * scale);

        float lensX = barX + Math.Clamp(sweep, 0.02f, 0.98f) * (barWidth - 24 * scale);
        DrawMagnifier(g, lensX, barY + barHeight / 2f, scale);
    }

    private static void DrawEyes(Graphics g, float cx, float y, float s)
    {
        PointF[] left = {
            new(cx-280*s,y-15*s), new(cx-205*s,y+12*s), new(cx-155*s,y+48*s),
            new(cx-90*s,y+60*s), new(cx-42*s,y+94*s), new(cx-145*s,y+88*s),
            new(cx-205*s,y+66*s), new(cx-242*s,y+28*s)
        };
        PointF[] right = left.Select(p => new PointF(2*cx-p.X,p.Y)).ToArray();
        using var glow = new SolidBrush(Color.FromArgb(28, 255, 0, 0));
        using var red = new SolidBrush(Color.FromArgb(255, 245, 0, 8));
        for (int i=5;i>=1;i--)
        {
            using var pathL = new GraphicsPath(); pathL.AddPolygon(left.Select(p=>new PointF(cx+(p.X-cx)*(1+i*.008f), y+(p.Y-y)*(1+i*.008f))).ToArray());
            using var pathR = new GraphicsPath(); pathR.AddPolygon(right.Select(p=>new PointF(cx+(p.X-cx)*(1+i*.008f), y+(p.Y-y)*(1+i*.008f))).ToArray());
            g.FillPath(glow,pathL); g.FillPath(glow,pathR);
        }
        g.FillPolygon(red,left); g.FillPolygon(red,right);
    }

    private static void DrawMagnifier(Graphics g, float x, float y, float s)
    {
        float r=18*s;
        using var glow = new Pen(Color.FromArgb(65,120,150,255), 8*s);
        using var pen = new Pen(Color.FromArgb(190,205,220,255), 2.5f*s);
        g.DrawEllipse(glow,x-r,y-r,r*2,r*2);
        g.DrawEllipse(pen,x-r,y-r,r*2,r*2);
        g.DrawLine(pen,x+r*.68f,y+r*.68f,x+r*1.75f,y+r*1.75f);
    }

    private void DrawCenteredText(Graphics g, string text, Font font, Color color, float y, float spacing)
    {
        using (font)
        using (var brush = new SolidBrush(color))
        {
            var widths = text.Select(c => g.MeasureString(c.ToString(),font).Width).ToArray();
            float total = widths.Sum() + spacing * Math.Max(0,text.Length-1);
            float x = (ClientSize.Width-total)/2f;
            for(int i=0;i<text.Length;i++)
            {
                g.DrawString(text[i].ToString(),font,brush,x,y);
                x += widths[i]+spacing;
            }
        }
    }
}

internal static class GraphicsExtensions
{
    public static void DrawRoundedRectangle(this Graphics g, Pen pen, float x, float y, float width, float height, float radius)
    {
        using var path = new GraphicsPath();
        float d=radius*2;
        path.AddArc(x,y,d,d,180,90); path.AddArc(x+width-d,y,d,d,270,90);
        path.AddArc(x+width-d,y+height-d,d,d,0,90); path.AddArc(x,y+height-d,d,d,90,90);
        path.CloseFigure(); g.DrawPath(pen,path);
    }
}