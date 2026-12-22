namespace OpenBot.API.Utils;

/// <summary>
/// Provides time/date-related utilities for OpenBot modules and extensions.
/// </summary>
public static class TimeUtils
{
    /// <summary>
    /// [0.4.0-beta]<br/>
    /// Converts the given DateTime to Unix seconds (epoch) -- seconds since Jan 1 1970 00:00.
    /// </summary>
    /// <param name="dt">DateTime to convert</param>
    /// <returns>Number of seconds between given DateTime and the beginning of Unix time.</returns>
    public static long DateTimeToUnixSeconds(DateTime dt)
    {
        DateTimeOffset offset = dt;
        return offset.ToUnixTimeSeconds();
    }

    /// <summary>
    /// [0.4.0-beta]<br/>
    /// Converts the given DateTime to Unix milliseconds -- milliseconds since Jan 1 1970 00:00.
    /// </summary>
    /// <param name="dt">DateTime to convert</param>
    /// <returns>Number of milliseconds between given DateTime and the beginning of Unix time.</returns>
    public static long DateTimeToUnixMilliseconds(DateTime dt)
    {
        DateTimeOffset offset = dt;
        return offset.ToUnixTimeMilliseconds();
    }

    /// <summary>
    /// [0.4.0-beta]<br/>
    /// Converts the given Unix seconds (epoch) to a <c>DateTime</c> point in time.
    /// </summary>
    /// <param name="sec">Number of seconds, since the beginning of Unix time, to the moment</param>
    /// <returns>The date and time (<c>DateTime</c>)</returns>
    public static DateTime UnixSecondsToDateTime(long sec)
    {
        DateTimeOffset offset = DateTimeOffset.FromUnixTimeSeconds(sec);
        return offset.DateTime;
    }

    /// <summary>
    /// [0.4.0-beta]<br/>
    /// Converts the given Unix milliseconds to a <c>DateTime</c> point in time.
    /// </summary>
    /// <param name="msec">Number of seconds, since the beginning of Unix time, to the moment</param>
    /// <returns>The date and time (<c>DateTime</c>)</returns>
    public static DateTime UnixMillisecondsToDateTime(long msec)
    {
        DateTimeOffset offset = DateTimeOffset.FromUnixTimeMilliseconds(msec);
        return offset.DateTime;
    }
}