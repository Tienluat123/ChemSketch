using System;

namespace ChemSketch.ViewModels;

public sealed partial class MainWindowViewModel
{
    private int stateChangeDepth;
    private bool stateChangePending;

    private IDisposable DeferStateNotifications()
    {
        stateChangeDepth++;
        return new StateChangeScope(this);
    }

    protected override void RaisePropertyChanged(string? propertyName = null)
    {
        if (stateChangeDepth > 0)
        {
            stateChangePending = true;
            return;
        }
        // Lựa chọn/document ảnh hưởng nhiều thuộc tính suy ra. null cập nhật toàn bộ binding.
        base.RaisePropertyChanged();
    }

    private sealed class StateChangeScope : IDisposable
    {
        private MainWindowViewModel? owner;
        public StateChangeScope(MainWindowViewModel owner) => this.owner = owner;
        public void Dispose()
        {
            var target = owner;
            if (target is null) return;
            owner = null;
            target.stateChangeDepth--;
            if (target.stateChangeDepth == 0 && target.stateChangePending)
            {
                target.stateChangePending = false;
                target.RaisePropertyChanged();
            }
        }
    }
}
