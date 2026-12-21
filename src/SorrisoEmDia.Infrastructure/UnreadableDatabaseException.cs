namespace SorrisoEmDia.Infrastructure;

/// <summary>
/// The database file is there but the key does not open it: the Android Keystore lost the key, or the file
/// came from another phone. Retrying will not help; the app can only set the file aside and start again.
/// </summary>
public sealed class UnreadableDatabaseException(Exception inner)
    : Exception("The database cannot be opened with this key.", inner);
