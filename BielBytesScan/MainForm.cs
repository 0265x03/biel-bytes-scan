using System.Text;
using BielBytesScan.Core;
namespace BielBytesScan;
public sealed class MainForm : Form
{
    private readonly ScanVisual visual = new();
    private readonly Label status = new();
    private readonly Label stats = new();
    private readonly ListView results = new();
    private readonly TextBox details = new();
    private readonly Button stop = new();
    private readonly Button rescan = new();
    private readonly Button export = new();
    private readonly Dictionary<ScanResult,ListViewItem> rows = new();
    private CancellationTokenSource? cts;
    private bool running;

    public MainForm()
    {
        Text="Biel Bytes - Scan";
        BackColor=Theme.Bg; ForeColor=Theme.Text;
        Font=new Font("Segoe UI",9.5f);
        MinimumSize=new Size(900,650); Size=new Size(1100,760);
        StartPosition=FormStartPosition.CenterScreen;
        BuildUi();
        Shown += async (_,_) => { status.Text=await ApiClient.PingAsync(); await StartScan(); };
        FormClosing += (_,_) => cts?.Cancel();
    }

    private void BuildUi()
    {
        var top=new Panel { Dock=DockStyle.Top,Height=48,BackColor=Theme.Bg,Padding=new Padding(18,8,18,4) };
        var title=new Label { Text="BIEL BYTES  /  SYSTEM SCAN",AutoSize=true,ForeColor=Color.White,Font=new Font("Consolas",16,FontStyle.Bold),Dock=DockStyle.Left };
        var api=new Label { Text="● API DISCloud",AutoSize=true,ForeColor=Color.FromArgb(255,95,50),Dock=DockStyle.Right,Padding=new Padding(0,8,8,0) };
        top.Controls.Add(title); top.Controls.Add(api);

        visual.Dock=DockStyle.Top;
        var toolbar=new FlowLayoutPanel { Dock=DockStyle.Top,Height=48,Padding=new Padding(18,5,8,5),BackColor=Theme.Panel,WrapContents=false };
        StyleButton(stop,"PARAR"); StyleButton(rescan,"REINICIAR"); StyleButton(export,"EXPORTAR CSV");
        stop.Click+=(_,_)=>cts?.Cancel();
        rescan.Click+=async (_,_)=>await StartScan();
        export.Click+=(_,_)=>ExportCsv();
        toolbar.Controls.AddRange(new Control[]{stop,rescan,export});

        stats.Dock=DockStyle.Top; stats.Height=34; stats.Padding=new Padding(20,9,0,0);
        stats.ForeColor=Theme.Muted; stats.BackColor=Theme.Panel;
        results.Dock=DockStyle.Fill; results.View=View.Details; results.FullRowSelect=true;
        results.GridLines=false; results.HideSelection=false; results.BackColor=Theme.Bg; results.ForeColor=Theme.Text;
        results.BorderStyle=BorderStyle.None; results.Font=new Font("Consolas",9);
        foreach(var c in new (string,int)[]{("STATUS",105),("SCORE",60),("ARQUIVO / PROCESSO",220),("TIPO",75),("SHA-256",310),("API",150)})
            results.Columns.Add(c.Item1,c.Item2);
        results.SelectedIndexChanged+=(_,_)=>ShowDetails();

        details.Dock=DockStyle.Bottom; details.Height=118; details.Multiline=true; details.ReadOnly=true;
        details.ScrollBars=ScrollBars.Vertical; details.BackColor=Theme.Panel; details.ForeColor=Theme.Text;
        details.BorderStyle=BorderStyle.FixedSingle; details.Font=new Font("Consolas",9);

        status.Dock=DockStyle.Bottom; status.Height=28; status.Padding=new Padding(16,6,0,0);
        status.BackColor=Theme.Panel; status.ForeColor=Theme.Muted;

        Controls.Add(results); Controls.Add(details); Controls.Add(status); Controls.Add(stats);
        Controls.Add(toolbar); Controls.Add(visual); Controls.Add(top);
        top.BringToFront();
    }

    private static void StyleButton(Button b,string text)
    {
        b.Text=text; b.AutoSize=true; b.Height=32; b.FlatStyle=FlatStyle.Flat;
        b.FlatAppearance.BorderColor=Theme.Border; b.BackColor=Theme.Panel;
        b.ForeColor=Theme.Text; b.Font=new Font("Consolas",9,FontStyle.Bold);
        b.Padding=new Padding(12,2,12,2); b.Cursor=Cursors.Hand;
    }

    private async Task StartScan()
    {
        if(running) return;
        cts?.Dispose(); cts=new CancellationTokenSource(); running=true;
        rows.Clear(); results.Items.Clear(); details.Clear();
        visual.Progress=1; visual.Stage="INICIANDO VARREDURA AUTOMÁTICA"; visual.Invalidate();
        stop.Enabled=true; rescan.Enabled=false; export.Enabled=false;
        status.Text="Preparando análise completa das unidades locais...";
        try
        {
            await SystemScanner.RunAsync(
                AddResult,
                p=>Ui(()=>{
                    visual.Stage=p.Message;
                    visual.Progress=(int)Math.Min(94, 8 + p.Files/250.0);
                    visual.Invalidate();
                    stats.Text=$"ARQUIVOS ANALISADOS: {p.Files:N0}     UNIDADES: {p.Drives}     RESULTADOS: {rows.Count:N0}";
                    status.Text=p.Message;
                }),
                (r,value)=>Ui(()=>{
                    r.ApiStatus=value;
                    if(rows.TryGetValue(r,out var item) && item.ListView!=null) item.SubItems[5].Text=value;
                }),
                cts.Token);
            visual.Progress=100;
            visual.Stage=cts.IsCancellationRequested?"ANÁLISE INTERROMPIDA":"ANÁLISE CONCLUÍDA";
            status.Text=cts.IsCancellationRequested?"Análise interrompida pelo usuário.":"Verificação concluída. Resultados enviados à API quando disponíveis.";
        }
        catch(OperationCanceledException){visual.Stage="ANÁLISE INTERROMPIDA";status.Text="Análise interrompida.";}
        catch(Exception ex){visual.Stage="ERRO NA ANÁLISE";status.Text="Falha: "+ex.Message;}
        finally
        {
            visual.Invalidate(); running=false; stop.Enabled=false; rescan.Enabled=true; export.Enabled=rows.Count>0;
            stats.Text=$"RESULTADOS: {rows.Count:N0}     STATUS: {(cts?.IsCancellationRequested==true?"INTERROMPIDO":"FINALIZADO")}";
        }
    }

    private void AddResult(ScanResult r)=>Ui(()=>{
        var item=new ListViewItem(r.Error!=null?"ERRO":r.VerdictText){Tag=r};
        item.ForeColor=r.Error!=null?Theme.Muted:r.Verdict switch{Verdict.AltoRisco=>Theme.Red,Verdict.Suspeito=>Theme.Orange,_=>Color.LightGreen};
        item.SubItems.Add(r.Score.ToString());
        item.SubItems.Add(r.Pid.HasValue?$"{r.Name} [{r.Pid}]":r.Name);
        item.SubItems.Add(r.Kind);
        item.SubItems.Add(r.Sha256);
        item.SubItems.Add(r.ApiStatus);
        results.Items.Add(item); rows[r]=item;
        export.Enabled=true;
    });

    private void ShowDetails()
    {
        if(results.SelectedItems.Count==0){details.Clear();return;}
        if(results.SelectedItems[0].Tag is not ScanResult r)return;
        var b=new StringBuilder();
        b.AppendLine($"ITEM: {r.Name}  PID: {r.Pid?.ToString()??"-"}");
        b.AppendLine($"CAMINHO: {r.Path}");
        b.AppendLine($"SHA-256: {r.Sha256}");
        b.AppendLine($"VEREDITO HEURÍSTICO: {r.VerdictText}  SCORE: {r.Score}/100  API: {r.ApiStatus}");
        if(r.Error!=null)b.AppendLine("OBSERVAÇÃO: "+r.Error);
        foreach(var i in r.Indicators)b.AppendLine($"  +{i.Weight} {i.Text}");
        b.AppendLine("Nota: alertas heurísticos não confirmam malware; arquivos protegidos podem não ser acessíveis.");
        details.Text=b.ToString();
    }

    private void ExportCsv()
    {
        using var dialog=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName=$"BielBytesScan_{DateTime.Now:yyyyMMdd_HHmmss}.csv"};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        var b=new StringBuilder("Status;Score;Nome;PID;Tipo;SHA256;API;Caminho;Indicadores\r\n");
        foreach(var r in rows.Keys)
            b.AppendLine(string.Join(';',Q(r.VerdictText),r.Score,Q(r.Name),r.Pid?.ToString()??"",Q(r.Kind),r.Sha256,Q(r.ApiStatus),Q(r.Path),Q(string.Join(" | ",r.Indicators.Select(x=>x.Text)))));
        File.WriteAllText(dialog.FileName,b.ToString(),new UTF8Encoding(true));
        status.Text="Relatório CSV exportado.";
    }
    private static string Q(string s)=>"\""+s.Replace("\"","\"\"")+"\"";
    private void Ui(Action action){if(IsDisposed||!IsHandleCreated)return;try{if(InvokeRequired)BeginInvoke(action);else action();}catch(ObjectDisposedException){}}
}