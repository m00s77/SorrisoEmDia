using System.Globalization;
using SorrisoEmDia.Domain;

namespace SorrisoEmDia.Mobile;

public partial class MainPage : ContentPage
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-PT");

    public MainPage(TimeProvider clock)
    {
        InitializeComponent();

        // Sample data, only to prove that the domain runs on the phone. Replaced by the real setup in step 3.
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var plan = new AlignerChangePlan(startedOn: today, daysPerAligner: 14, stock: new Supply(5));

        DaysLeftLabel.Text = $"{plan.DaysLeft(today)} dias";
        ChangeOnLabel.Text = $"Próxima troca: {plan.ChangeOn.ToString("ddd, d 'de' MMMM", Portuguese)}";
    }
}
