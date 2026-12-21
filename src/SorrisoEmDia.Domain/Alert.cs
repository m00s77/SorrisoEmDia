namespace SorrisoEmDia.Domain;

public enum AlertKind
{
    AlignerLastDay,
    AlignerChangeDue,
    RestockNeeded,
    BookAppointment,
    AppointmentTomorrow,
    AppointmentToday,
    ConfirmAppointment,
    ElasticsRestockNeeded,
    ElasticsResume,
}

/// <summary>Something the user should know on a given day. Carries no text: the UI translates it.</summary>
/// <param name="DueOn">The date the alert is about, not the day it is shown.</param>
/// <param name="FirstReminderOn">The day of its first notification. Later ones are counted from here.</param>
public sealed record Alert(AlertKind Kind, DateOnly DueOn, DateOnly FirstReminderOn);
