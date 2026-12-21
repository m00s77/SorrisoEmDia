using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>The domain names the broken rule; the screen says it in Portuguese.</summary>
internal static class ErrorMessages
{
    public const string Unexpected = "Não foi possível guardar. Tente outra vez.";

    public static string For(DomainError error) => error switch
    {
        DomainError.InvalidDuration => "Os dias por alinhador têm de estar entre 1 e 365.",
        DomainError.InvalidQuantity => "O stock não pode ser negativo.",
        DomainError.InvalidAlignerNumber => "O alinhador atual não pode passar do total.",
        DomainError.FewerThanRecorded => "Já registou mais trocas na app do que esse número.",
        DomainError.DateBeforeStart => "Essa data é anterior ao início do alinhador anterior.",
        DomainError.DateInFuture => "A data não pode ser no futuro.",
        DomainError.DateInPast => "A data não pode ser no passado.",
        DomainError.InvalidElastics => "Os elásticos têm de ser de 1 a 9 saquetas, com 1 a 200 cada, e de 1 a 12 trocas por dia.",
        DomainError.InvalidInterval => "O intervalo entre consultas tem de ser de 2 a 104 semanas.",
        DomainError.NoAppointmentBooked => "Não há nenhuma consulta marcada.",
        DomainError.OutOfStock => "Não há alinhadores em stock. Acerte o stock antes de confirmar.",
        DomainError.TreatmentFinished => "O tratamento já terminou.",
        DomainError.NothingToUndo => "Não há nenhuma troca para anular.",
        DomainError.InvalidSnapshot => "Os dados guardados não puderam ser lidos.",
        DomainError.DocumentEmpty => "O ficheiro está vazio.",
        DomainError.DocumentTooLarge => "O ficheiro é grande demais. O máximo são 20 MB.",
        _ => Unexpected,
    };
}
