using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using ChemSketch.Infrastructure.Recovery;

namespace ChemSketch.Views;

public partial class MainWindow
{
    private readonly RecoveryStore recoveryStore = new();
    private readonly SemaphoreSlim recoveryGate = new(1, 1);
    private DispatcherTimer? recoveryTimer;
    private bool suppressRecovery;
    private bool closingConfirmed;
    private bool confirmingClose;
    private long lastRecoveryRevision = -1;
    private Guid lastRecoveryId;

    private void InitializeRecovery()
    {
        Opened += async (_, _) =>
        {
            try
            {
                var entry = await recoveryStore.LatestAsync();
                if (entry is not null)
                {
                    var choice = await new RecoveryDialog(entry).ShowDialog<int>(this);
                    if (choice == 1 && !viewModel.Session.IsDirty)
                    {
                        viewModel.OpenDocument(entry.Document, entry.OriginalPath, recovered: true);
                        UpdateView();
                        Canvas.FitToDrawing();
                        StatusLabel.Text = "Đã khôi phục bản nháp. Hãy lưu khi hoàn tất.";
                    }
                    else if (choice == 2)
                        await recoveryStore.RemoveAsync(entry.Document.Id);
                }
            }
            catch (Exception error)
            {
                StatusLabel.Text = "Không đọc được bản khôi phục: " + error.Message;
            }
            recoveryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            recoveryTimer.Tick += async (_, _) => await WriteRecoveryAsync();
            recoveryTimer.Start();
        };
        Closing += HandleWindowClosing;
        Closed += (_, _) => recoveryTimer?.Stop();
    }

    private async Task WriteRecoveryAsync()
    {
        if (suppressRecovery || !viewModel.Session.IsDirty || !await recoveryGate.WaitAsync(0))
            return;
        try
        {
            var session = viewModel.Session;
            var revision = session.Revision;
            if (lastRecoveryId == session.Document.Id && lastRecoveryRevision == revision)
                return;
            await recoveryStore.WriteAsync(session.Document.DeepClone(), viewModel.CurrentFilePath);
            lastRecoveryId = session.Document.Id;
            lastRecoveryRevision = revision;
            if (!session.IsDirty || suppressRecovery)
                await recoveryStore.RemoveAsync(session.Document.Id);
        }
        catch (Exception error)
        {
            RecoveryStateText.Text = "Chưa tạo được bản khôi phục: " + error.Message;
        }
        finally { recoveryGate.Release(); }
    }

    private async Task RemoveRecoveryAsync(Guid id)
    {
        await recoveryGate.WaitAsync();
        try
        {
            await recoveryStore.RemoveAsync(id);
            lastRecoveryRevision = -1;
        }
        finally { recoveryGate.Release(); }
    }

    private async Task<bool> ConfirmUnsavedAsync()
    {
        if (!viewModel.Session.IsDirty)
            return true;
        var decision = await new UnsavedChangesDialog().ShowDialog<UnsavedChangesDecision>(this);
        if (decision == UnsavedChangesDecision.Save)
            return await SaveDocumentAsync(fromTransition: true) && !viewModel.Session.IsDirty;
        if (decision != UnsavedChangesDecision.Discard)
            return false;
        suppressRecovery = true;
        await RemoveRecoveryAsync(viewModel.Session.Document.Id);
        return true;
    }

    private async void HandleWindowClosing(object? sender, WindowClosingEventArgs args)
    {
        if (closingConfirmed)
            return;
        args.Cancel = true;
        if (confirmingClose || isFileOperationInProgress || viewModel.IsSaving || viewModel.IsOpening)
            return;
        confirmingClose = true;
        try
        {
            if (!await ConfirmUnsavedAsync())
                return;
            suppressRecovery = true;
            await RemoveRecoveryAsync(viewModel.Session.Document.Id);
            closingConfirmed = true;
            Close();
        }
        catch (Exception error) { suppressRecovery = false; StatusLabel.Text = "Chưa đóng bản vẽ: " + error.Message; }
        finally { confirmingClose = false; }
    }
}
