using System.Diagnostics;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>What every screen shares: one action at a time, and a message when it fails.</summary>
public abstract class PageViewModel : ObservableObject
{
    private string? _error;
    private bool _isBusy;

    public string? Error
    {
        get => _error;
        protected set
        {
            if (Set(ref _error, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>For what a page does itself, such as the backup, which asks through sheets.</summary>
    public void ShowError(string? message) => Error = message;

    public bool IsBusy
    {
        get => _isBusy;
        protected set
        {
            if (Set(ref _isBusy, value)) OnPropertyChanged(nameof(IsNotBusy));
        }
    }

    public bool IsNotBusy => !IsBusy;

    /// <param name="onFailure">Shows the last saved values again, after a refused change.</param>
    /// <returns>True when the action finished without an error.</returns>
    protected async Task<bool> RunAsync(Func<Task> action, Action? onFailure = null)
    {
        if (IsBusy) return false;

        IsBusy = true;
        Error = null;
        try
        {
            await action();
            return true;
        }
        catch (DomainException e)
        {
            Error = ErrorMessages.For(e.Error);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            Error = ErrorMessages.Unexpected;
        }
        finally
        {
            IsBusy = false;
        }

        onFailure?.Invoke();
        return false;
    }
}
