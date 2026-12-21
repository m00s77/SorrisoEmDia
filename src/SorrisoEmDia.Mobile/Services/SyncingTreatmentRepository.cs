using System.Diagnostics;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.Services;

/// <summary>
/// Every saved change also plans the reminders again and redraws the widget, whatever screen made it.
/// Those two never undo a save: if they fail, the app plans again the next time it opens.
/// </summary>
public sealed class SyncingTreatmentRepository(ITreatmentRepository inner, NotificationService notifications, ITreatmentWidget widget)
    : ITreatmentRepository
{
    public async Task<Treatment?> LoadAsync(CancellationToken cancellationToken = default) => await inner.LoadAsync(cancellationToken);

    public async Task SaveAsync(Treatment treatment, CancellationToken cancellationToken = default)
    {
        await inner.SaveAsync(treatment, cancellationToken);

        try
        {
            widget.Publish(treatment);
            await notifications.RescheduleAsync(cancellationToken);
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
        }
    }
}
