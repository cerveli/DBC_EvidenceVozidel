using System.Windows.Input;

namespace Parkoviste;

public sealed class RelayCommand(Action akce, Func<bool>? povoleno = null) : ICommand
{
    public bool CanExecute(object? parameter) => povoleno?.Invoke() ?? true;
    public void Execute(object? parameter)
    {
        if (CanExecute(parameter)) akce();
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}
