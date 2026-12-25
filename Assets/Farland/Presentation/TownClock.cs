using System;
using UnityEngine;

namespace Farland.Presentation
{
    public enum TownPeriod
    {
        [InspectorName("自動（端末時刻）")]
        Auto,

        [InspectorName("朝")]
        Morning,

        [InspectorName("昼")]
        Day,

        [InspectorName("夕方")]
        Evening,

        [InspectorName("夜")]
        Night,
    }

    // Local time only controls presentation. No clock data enters saves or battle rules.
    public static class TownClock
    {
        public static TownPeriod AtHour(int hour) =>
            hour switch
            {
                < 0 or > 23 => throw new ArgumentOutOfRangeException(nameof(hour)),
                < 5 => TownPeriod.Night,
                < 10 => TownPeriod.Morning,
                < 16 => TownPeriod.Day,
                < 19 => TownPeriod.Evening,
                _ => TownPeriod.Night,
            };

        public static string Label(this TownPeriod period) =>
            period switch
            {
                TownPeriod.Morning => "朝",
                TownPeriod.Day => "昼",
                TownPeriod.Evening => "夕方",
                TownPeriod.Night => "夜",
                _ => "自動",
            };
    }
}
