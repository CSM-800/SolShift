using System;
using System.Collections.Generic;
using System.Globalization;

namespace SolShift
{
    internal enum Theme { Dark, Light }

    internal sealed class Location
    {
        public double Latitude { get; }
        public double Longitude { get; }

        private Location(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        public static Location Parse(string latitude, string longitude)
        {
            return new Location(ParseCoordinate(latitude, 90, "Der Breitengrad"),
                ParseCoordinate(longitude, 180, "Der Längengrad"));
        }

        private static double ParseCoordinate(string input, int limit, string label)
        {
            const NumberStyles styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint |
                NumberStyles.AllowExponent;
            if (!double.TryParse(input.Trim().Replace(',', '.'), styles, CultureInfo.InvariantCulture,
                    out var value) || double.IsNaN(value) || value < -limit || value > limit)
                throw new FormatException($"{label} muss zwischen −{limit} und {limit} liegen.");
            return value;
        }
    }

    internal sealed class ThemeOverride
    {
        public Theme Mode { get; }
        public DateTimeOffset Until { get; }

        public ThemeOverride(Theme mode, DateTimeOffset until)
        {
            Mode = mode;
            Until = until;
        }

        public bool IsActive(DateTimeOffset now) => now < Until;
    }

    internal sealed class SolarEvent
    {
        public DateTimeOffset At { get; }
        public Theme Mode { get; }

        public SolarEvent(DateTimeOffset at, Theme mode)
        {
            At = at;
            Mode = mode;
        }
    }

    internal sealed class SolarSchedule
    {
        private const double Radians = Math.PI / 180;
        private static readonly double Horizon = Math.Cos(90.833 * Radians);
        private readonly double latitude;
        private readonly double longitude;

        public SolarSchedule(Location location)
        {
            latitude = location.Latitude * Radians;
            longitude = location.Longitude;
        }

        public Theme ModeAt(DateTimeOffset at) =>
            HeightAboveHorizon(at.ToUniversalTime()) >= 0 ? Theme.Light : Theme.Dark;

        public Theme EffectiveModeAt(DateTimeOffset at, ThemeOverride manual) =>
            manual != null && manual.IsActive(at) ? manual.Mode : ModeAt(at);

        public SolarEvent NextAfter(DateTimeOffset at)
        {
            var day = UtcDay(at);
            for (var offset = 0; offset <= 370; offset++)
            {
                foreach (var transition in EventsOnUtcDay(day.AddDays(offset)))
                    if (transition.At > at)
                        return transition;
            }
            return null;
        }

        public IEnumerable<SolarEvent> EventsOnLocalDay(DateTimeOffset at, TimeZoneInfo zone)
        {
            var localDate = TimeZoneInfo.ConvertTime(at, zone).Date;
            var anchor = new DateTimeOffset(localDate, TimeSpan.Zero);
            for (var offset = -1; offset <= 1; offset++)
            {
                foreach (var transition in EventsOnUtcDay(anchor.AddDays(offset)))
                    if (TimeZoneInfo.ConvertTime(transition.At, zone).Date == localDate)
                        yield return transition;
            }
        }

        private static DateTimeOffset UtcDay(DateTimeOffset at) =>
            new DateTimeOffset(at.UtcDateTime.Date, TimeSpan.Zero);

        private IEnumerable<SolarEvent> EventsOnUtcDay(DateTimeOffset day)
        {
            // Find the crossings of the NOAA sunrise/sunset zenith. Also sample the
            // daily extrema so short daylight or twilight-free night intervals are found.
            var samples = new double[27];
            for (var i = 0; i < samples.Length; i++)
                samples[i] = HeightAboveHorizon(day.AddHours(i - 1));

            var points = new List<DateTimeOffset> { day, day.AddDays(1) };
            for (var hour = 0; hour <= 24; hour++)
            {
                var previous = samples[hour];
                var current = samples[hour + 1];
                var next = samples[hour + 2];
                var center = day.AddHours(hour);
                if (hour > 0 && hour < 24)
                    points.Add(center);
                if (current > previous && current >= next)
                    points.Add(Extremum(center, true));
                if (current < previous && current <= next)
                    points.Add(Extremum(center, false));
            }
            points.Sort();

            var left = day.AddTicks(-1);
            var leftIsDay = HeightAboveHorizon(left) >= 0;
            foreach (var right in points)
            {
                if (right < day || right > day.AddDays(1))
                    continue;
                var rightIsDay = HeightAboveHorizon(right) >= 0;
                if (leftIsDay != rightIsDay)
                {
                    var crossing = Crossing(left, right, rightIsDay);
                    if (crossing < day.AddDays(1))
                        yield return new SolarEvent(crossing, rightIsDay ? Theme.Light : Theme.Dark);
                }
                left = right;
                leftIsDay = rightIsDay;
            }
        }

        private DateTimeOffset Extremum(DateTimeOffset center, bool maximum)
        {
            var left = center.AddHours(-1);
            var right = center.AddHours(1);
            while ((right - left).TotalSeconds > 0.1)
            {
                var third = (right - left).Ticks / 3;
                var first = left.AddTicks(third);
                var second = right.AddTicks(-third);
                if ((HeightAboveHorizon(first) < HeightAboveHorizon(second)) == maximum)
                    left = first;
                else
                    right = second;
            }
            return left.AddTicks((right - left).Ticks / 2);
        }

        private DateTimeOffset Crossing(DateTimeOffset left, DateTimeOffset right, bool rightIsDay)
        {
            while ((right - left).Ticks > 1)
            {
                var middle = left.AddTicks((right - left).Ticks / 2);
                if ((HeightAboveHorizon(middle) >= 0) == rightIsDay)
                    right = middle;
                else
                    left = middle;
            }
            return right;
        }

        private double HeightAboveHorizon(DateTimeOffset utc)
        {
            // NOAA General Solar Position Calculations. East longitude is positive.
            var minutes = utc.TimeOfDay.TotalMinutes;
            var days = DateTime.IsLeapYear(utc.Year) ? 366 : 365;
            var year = 2 * Math.PI / days * (utc.DayOfYear - 1 + (minutes - 720) / 1440);
            var equationOfTime = 229.18 * (0.000075 + 0.001868 * Math.Cos(year) - 0.032077 * Math.Sin(year)
                - 0.014615 * Math.Cos(2 * year) - 0.040849 * Math.Sin(2 * year));
            var declination = 0.006918 - 0.399912 * Math.Cos(year) + 0.070257 * Math.Sin(year)
                - 0.006758 * Math.Cos(2 * year) + 0.000907 * Math.Sin(2 * year)
                - 0.002697 * Math.Cos(3 * year) + 0.00148 * Math.Sin(3 * year);
            var hourAngle = ((minutes + equationOfTime + 4 * longitude) / 4 - 180) * Radians;
            return Math.Sin(latitude) * Math.Sin(declination)
                + Math.Cos(latitude) * Math.Cos(declination) * Math.Cos(hourAngle) - Horizon;
        }
    }
}
