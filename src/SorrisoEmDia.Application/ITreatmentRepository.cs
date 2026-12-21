using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Application;

/// <summary>The app keeps a single treatment. Saving replaces it whole.</summary>
public interface ITreatmentRepository
{
    /// <returns>Null until the user finishes the setup.</returns>
    Task<Treatment?> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(Treatment treatment, CancellationToken cancellationToken = default);
}
