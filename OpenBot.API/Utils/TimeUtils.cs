namespace OpenBot.API.Utils;

/// <summary>
/// Provides time/date-related utilities for OpenBot modules and extensions.
/// </summary>
public static class TimeUtils
{
    public static long DateTimeToUnixSeconds(DateTime dt)
    {
        DateTimeOffset offset = dt;
        return offset.ToUnixTimeSeconds();
    }

    public static long DateTimeToUnixMilliseconds(DateTime dt)
    {
        DateTimeOffset offset = dt;
        return offset.ToUnixTimeMilliseconds();
    }

    public static DateTime UnixSecondsToDateTime(long sec)
    {
        DateTimeOffset offset = DateTimeOffset.FromUnixTimeSeconds(sec);
        return offset.DateTime;
    }

    public static DateTime UnixMillisecondsToDateTime(long msec)
    {
        DateTimeOffset offset = DateTimeOffset.FromUnixTimeMilliseconds(msec);
        return offset.DateTime;
    }
}