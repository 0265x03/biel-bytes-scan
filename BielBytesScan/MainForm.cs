using System.Runtime.InteropServices;
using BielBytesScan.Core;

namespace BielBytesScan;

public sealed class MainForm : Form
{
    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private readonly ScanVisual visual = new();
    private readonly System.Windows.Forms.Timer progressTimer = new() { Interval = 250 };
    private CancellationTokenSource? cancellation;
    private long scannedFiles;
    private bool scanStarted;

    public MainForm()
    {
        BackColor = Color.Black;
        ForeColor = Color.White;
        FormBorderStyle = FormBorderStyle.Sizable;
        Text = "Biel Bytes - Scan";
        ControlBox = true;
        MinimizeBox = true;
        MaximizeBox = true;
        ShowIcon = true;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 620);
        MinimumSize = new Size(760, 430);
        MaximizeBox = true;
        MinimizeBox = true;
        KeyPreview = true;
        Controls.Add(visual);
        visual.BringToFront();

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                cancellation?.Cancel();
                Close();
            }
        };
        FormClosing += (_, _) => cancellation?.Cancel();
        Shown += async (_, _) =>
        {
            ApplyDarkTitleBar();
            if (scanStarted) return;
            scanStarted = true;
            await RunFullScanAsync();
        };
        progressTimer.Tick += (_, _) => AdvanceVisualFromCurrentWork();
    }


    private void ApplyDarkTitleBar()
    {
        try
        {
            int dark = 1;
            if (DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
        }
        catch { }
    }

    private async Task RunFullScanAsync()
    {
        cancellation = new CancellationTokenSource();
        scannedFiles = 0;
        visual.Completed = false;
        visual.Progress = 1;
        visual.FinalText = "SCAN COMPLETED";
        visual.Invalidate();
        progressTimer.Start();

        try
        {
            // Toda a coleta permanece em memória; nenhum nome, caminho ou resultado
            // parcial é apresentado na interface.
            List<ScanResult> report = await SystemScanner.RunAsync(
                progress =>
                {
                    Interlocked.Exchange(ref scannedFiles, progress.Files);
                    if (progress.Stage == "MEMORY")
                        SetProgress((int)Math.Clamp(progress.Files, 2, 7));
                    else if (progress.Stage == "FILES")
                        SetProgress(Math.Min(88, 8 + (int)(Math.Log10(progress.Files + 1) * 24)));
                    else if (progress.Stage == "REPORT")
                        SetProgress(90);
                },
                cancellation.Token);

            cancellation.Token.ThrowIfCancellationRequested();
            SetProgress(92);

            // O scan local termina primeiro. Só então o relatório é enviado.
            ApiSendSummary upload = await ApiClient.SendReportAsync(
                report,
                (done, total) =>
                {
                    int value = total <= 0 ? 99 : 92 + (int)(7.0 * done / total);
                    SetProgress(Math.Min(99, value));
                },
                cancellation.Token);

            cancellation.Token.ThrowIfCancellationRequested();
            if (!upload.Success)
            {
                ShowFinal("SCAN FAILED");
                return;
            }

            SetProgress(100);
            ShowFinal("SCAN COMPLETED");
        }
        catch (OperationCanceledException)
        {
            ShowFinal("SCAN CANCELLED");
        }
        catch
        {
            // Não expõe logs, caminhos, exceções ou detalhes internos.
            ShowFinal("SCAN FAILED");
        }
        finally
        {
            progressTimer.Stop();
        }
    }

    private void AdvanceVisualFromCurrentWork()
    {
        if (visual.Completed) return;
        long count = Interlocked.Read(ref scannedFiles);
        if (count > 0)
        {
            int estimate = Math.Min(88, 8 + (int)(Math.Log10(count + 1) * 24));
            if (estimate > visual.Progress) SetProgress(estimate);
        }
    }

    private void SetProgress(int value)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            if (InvokeRequired) BeginInvoke(new Action<int>(SetProgress), value);
            else
            {
                visual.Progress = Math.Clamp(value, visual.Progress, 99);
                visual.Invalidate();
            }
        }
        catch (ObjectDisposedException) { }
    }

    private void ShowFinal(string text)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(ShowFinal), text); return; }
            visual.Completed = true;
            visual.FinalText = text;
            visual.Progress = 100;
            visual.Invalidate();
        }
        catch (ObjectDisposedException) { }
    }
}