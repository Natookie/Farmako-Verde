using UnityEngine;

public static class TimeOfDay
{
    public const int MinutesPerDay = 1440;

    public static int At(int hour, int minute) => (hour * 60 + minute) % MinutesPerDay;

    public static int Hour(int minutesSinceMidnight) => Mathf.FloorToInt(minutesSinceMidnight / 60f) % 24;
    public static int Minute(int minutesSinceMidnight) => minutesSinceMidnight % 60;

    public static bool IsBetween(int minutes, int fromInclusive, int toExclusive){
        int m = ((minutes % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
        int f = ((fromInclusive % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
        int t = ((toExclusive % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
        if(f == t) return false;
        if(f < t) return m >= f && m < t;
        return m >= f || m < t;
    }

    public static string FormatAmPm(int minutesSinceMidnight){
        int m = ((minutesSinceMidnight % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;
        int hour24 = m / 60;
        int minute = m % 60;
        int hour12 = hour24 % 12;
        if(hour12 == 0) hour12 = 12;
        string suffix = hour24 < 12 ? "AM" : "PM";
        return $"{hour12:00}:{minute:00} {suffix}";
    }
}