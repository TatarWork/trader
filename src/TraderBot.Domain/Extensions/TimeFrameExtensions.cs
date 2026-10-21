using TraderBot.Domain.Enums;

namespace TraderBot.Domain.Extensions
{
    public static class TimeFrameExtensions
    {
        public static int ToMinutes(this TimeFrame tf) => tf switch
        {
            TimeFrame.Min1 => 1,
            TimeFrame.Min5 => 5,
            TimeFrame.Min15 => 15,
            TimeFrame.Min30 => 30,
            TimeFrame.Hour1 => 60,
            TimeFrame.Hour2 => 120,
            TimeFrame.Hour4 => 240,
            TimeFrame.Day1 => 1440,
            _ => throw new ArgumentOutOfRangeException(nameof(tf), tf, "Unknown timeframe")
        };
    }
}
