namespace SorrisoEmDia.Domain.Tests;

internal static class Expect
{
    public static void Error(DomainError expected, Action act) =>
        Assert.Equal(expected, Assert.Throws<DomainException>(act).Error);

    public static void Kinds(IEnumerable<AlertKind> expected, IEnumerable<Alert> actual) =>
        Same(expected, actual.Select(alert => alert.Kind));

    public static void Same<T>(IEnumerable<T> expected, IEnumerable<T> actual) => Assert.Equal(expected, actual);
}
