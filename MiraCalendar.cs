using Wish;

namespace ForgottenGreenhouse
{
    internal enum MiraOutfit { Spring, Summer, Fall, Winter, Swimsuit, Halloween, Wedding }

    internal static class MiraCalendar
    {
        // Sun Haven starts its Halloween festival quest on the last day of fall.
        private const int HalloweenDay = 28;

        internal static MiraOutfit Select(DayCycle cycle, bool isSwimsuitBust, bool isHalloweenBust, bool isMarriageBust = false)
        {
            if (isMarriageBust) return MiraOutfit.Wedding;
            Season season = cycle == null ? Season.Spring : cycle.Season;
            if (isHalloweenBust || (season == Season.Fall && DayCycle.MonthDay == HalloweenDay))
                return MiraOutfit.Halloween;
            if (isSwimsuitBust)
                return MiraOutfit.Swimsuit;

            switch (season)
            {
                case Season.Summer:
                    int hour = cycle.Time.Hour;
                    return hour >= 13 && hour < 17 && !cycle.Raining && !cycle.Foggy
                        ? MiraOutfit.Swimsuit
                        : MiraOutfit.Summer;
                case Season.Fall: return MiraOutfit.Fall;
                case Season.Winter: return MiraOutfit.Winter;
                default: return MiraOutfit.Spring;
            }
        }
    }
}
