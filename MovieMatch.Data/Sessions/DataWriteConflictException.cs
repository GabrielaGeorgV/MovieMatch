namespace MovieMatch.Data.Sessions;

public sealed class DataWriteConflictException(Exception innerException)
    : Exception("The data changed during the write operation.", innerException)
{
}
