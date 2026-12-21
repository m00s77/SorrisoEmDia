using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile.Widget;

/// <summary>
/// The home screen widget shows only the days to the next aligner change, and opens the app when tapped.
/// It keeps the change date and the aligner number in plain preferences: no personal data, and it can be
/// drawn without opening the encrypted database. The days are counted again each time it is drawn.
/// </summary>
internal static class ChangeWidget
{
    private const string Shared = "widget";
    private const string ChangeOnKey = "change-on";
    private const string FinishedKey = "finished";

    /// <summary>Keeps what the widget needs and redraws it. Null when the treatment has no aligners.</summary>
    public static void Publish(Context context, AlignerChangePlan? plan)
    {
        if (plan is null)
        {
            Preferences.Default.Clear(Shared);
        }
        else
        {
            Preferences.Default.Set(ChangeOnKey, plan.ChangeOn.ToString("O"), Shared);
            Preferences.Default.Set(FinishedKey, plan.IsFinished, Shared);
        }

        UpdateAll(context);
    }

    public static void UpdateAll(Context context)
    {
        var manager = AppWidgetManager.GetInstance(context);
        if (manager is null) return;

        var ids = manager.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(typeof(ChangeWidgetProvider))));
        if (ids is null || ids.Length == 0) return;

        var views = Build(context);
        foreach (var id in ids) manager.UpdateAppWidget(id, views);
    }

    /// <returns>False when the launcher cannot add widgets on request: the user adds it by hand.</returns>
    public static bool RequestPin(Context context)
    {
        var manager = AppWidgetManager.GetInstance(context);
        if (manager is null || !manager.IsRequestPinAppWidgetSupported) return false;

        return manager.RequestPinAppWidget(new ComponentName(context, Java.Lang.Class.FromType(typeof(ChangeWidgetProvider))), null, null);
    }

    internal static RemoteViews Build(Context context)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.change_widget);
        var (big, label) = Texts(DateOnly.FromDateTime(DateTime.Now));

        views.SetTextViewText(Resource.Id.widget_days, big);
        views.SetTextViewText(Resource.Id.widget_label, label);
        views.SetOnClickPendingIntent(Resource.Id.widget_root, PendingIntent.GetActivity(
            context,
            0,
            new Intent(context, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop),
            PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable));
        return views;
    }

    /// <summary>The number stands out, as the name does in the logo; the words after it say what it counts.</summary>
    private static (string Big, string Label) Texts(DateOnly today)
    {
        if (!DateOnly.TryParseExact(Preferences.Default.Get(ChangeOnKey, string.Empty, Shared), "O", out var changeOn))
            return ("—", "Abra a app");

        if (Preferences.Default.Get(FinishedKey, false, Shared)) return ("✓", "Alinhadores concluídos");

        var daysLeft = changeOn.DayNumber - today.DayNumber;
        return daysLeft switch
        {
            > 1 => (daysLeft.ToString(), "dias para trocar"),
            1 => ("1", "dia para trocar"),
            0 => ("Hoje", "trocar de alinhador"),
            _ => ((-daysLeft).ToString(), -daysLeft == 1 ? "dia de atraso" : "dias de atraso"),
        };
    }
}

[BroadcastReceiver(Name = "pt.sorrisoemdia.app.ChangeWidgetProvider", Label = "Troca de alinhador", Exported = true)]
[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/change_widget_info")]
public sealed class ChangeWidgetProvider : AppWidgetProvider
{
    public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds)
    {
        if (context is null || appWidgetManager is null || appWidgetIds is null) return;

        var views = ChangeWidget.Build(context);
        foreach (var id in appWidgetIds) appWidgetManager.UpdateAppWidget(id, views);
    }
}
