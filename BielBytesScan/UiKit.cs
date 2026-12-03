using System.Drawing.Drawing2D;
namespace BielBytesScan;
internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(5, 7, 22);
    public static readonly Color Panel = Color.FromArgb(12, 16, 39);
    public static readonly Color Border = Color.FromArgb(39, 58, 112);
    public static readonly Color Red = Color.FromArgb(255, 55, 25);
    public static readonly Color Orange = Color.FromArgb(255, 105, 20);
    public static readonly Color Text = Color.FromArgb(230, 235, 255);
    public static readonly Color Muted = Color.FromArgb(135, 150, 190);
}
internal sealed class ScanVisual : Control
{
    public int Progress { get; set; }
    public string Stage { get; set; } = "INICIANDO ANÁLISE...";
    public ScanVisual()
    {
        DoubleBuffered = true;
        BackColor = Theme.Bg;
        Height = 250;
        Dock = DockStyle.Top;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        int w=ClientSize.Width;
        using var eyePen=new Pen(Theme.Red,5);
        using var glow=new Pen(Color.FromArgb(65,255,65,20),13);
        float cy=Height*0.48f;
        for(int i=0;i<2;i++)
        {
            float x=w/2f+(i==0?-92:20);
            var path=new GraphicsPath();
            if(i==0) path.AddBezier(x,cy,x+28,cy-30,x+64,cy-30,x+92,cy);
            else path.AddBezier(x,cy,x+28,cy-30,x+64,cy-30,x+92,cy);
            g.DrawPath(glow,path); g.DrawPath(eyePen,path); path.Dispose();
        }
        using var f=new Font("Consolas",10,FontStyle.Bold);
        using var b=new SolidBrush(Theme.Red);
        string label=Stage.ToUpperInvariant();
        var s=g.MeasureString(label,f);
        g.DrawString(label,f,b,(w-s.Width)/2,Height-82);
        int barW=Math.Min(560,w-60), barX=(w-barW)/2, barY=Height-48;
        using var bg=new SolidBrush(Color.FromArgb(28,54,104));
        using var border=new Pen(Color.FromArgb(65,105,180),1);
        g.FillRectangle(bg,barX,barY,barW,17); g.DrawRectangle(border,barX,barY,barW,17);
        int fill=(int)(barW*Math.Clamp(Progress,0,100)/100.0);
        if(fill>0) { using var grad=new LinearGradientBrush(new Rectangle(barX,barY,Math.Max(1,fill),17),Theme.Orange,Theme.Red,0f); g.FillRectangle(grad,barX,barY,fill,17); }
    }
}
internal sealed class NeonProgress : ProgressBar
{
    public NeonProgress() { SetStyle(ControlStyles.UserPaint,true); Height=8; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; g.Clear(Theme.Panel);
        int w=(int)(Width*(Value/(double)Math.Max(1,Maximum)));
        if(w>0) using(var brush=new LinearGradientBrush(ClientRectangle,Theme.Orange,Theme.Red,0f)) g.FillRectangle(brush,0,0,w,Height);
    }
}