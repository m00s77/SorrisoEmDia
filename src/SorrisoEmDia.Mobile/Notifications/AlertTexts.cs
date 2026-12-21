using System.Globalization;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.Notifications;

/// <summary>The domain's alerts carry no text: this is where they are worded, in Portuguese for now.</summary>
internal static class AlertTexts
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-PT");

    public static (string Title, string Text) For(AlertKind kind, DateOnly dueOn) => kind switch
    {
        AlertKind.AlignerLastDay => ("Último dia deste alinhador", "Amanhã é dia de trocar de alinhador."),
        AlertKind.AlignerChangeDue => ("Dia de trocar de alinhador", "Confirme na app quando trocar. O lembrete repete-se até confirmar."),
        AlertKind.RestockNeeded => ("Poucos alinhadores em casa", "Se o tratamento continua, peça mais à clínica."),
        AlertKind.BookAppointment => ("Está na altura de marcar consulta", $"A próxima consulta está prevista para {Date(dueOn)}."),
        AlertKind.AppointmentTomorrow => ("Consulta amanhã", $"Tem consulta {Date(dueOn)}."),
        AlertKind.AppointmentToday => ("Consulta hoje", "Tem consulta hoje. Veja a hora na app."),
        AlertKind.ConfirmAppointment => ("Já foi à consulta?", "Confirme na app, para contar a próxima a partir dela."),
        AlertKind.ElasticsRestockNeeded => ("Os elásticos estão a acabar", "Peça mais à clínica, ou registe na app os que recebeu."),
        AlertKind.ElasticsResume => ("Hoje volta aos elásticos", "A pausa acabou. A app volta a contar os elásticos."),
        _ => ("Sorriso em Dia", "Abra a app para ver o que mudou."),
    };

    private static string Date(DateOnly day) => day.ToString("dddd, d 'de' MMMM", Portuguese);
}
