using System;
using PavonisInteractive.TerraInvicta;

namespace ChinaPopulationDecline
{
    internal static class ChinaPopulationModel
    {
        public const double Target2040Millions = 1300.0;
        public const double Target2050Millions = 1250.0;

        // TITimeState uses 365.2422 days per campaign year.
        private const double DaysPerYear = 365.2422;
        private const double MinimumYearsRemaining = 1.0 / 12.0;
        private const double MinimumAnnualGrowth = -0.10;
        private const double MaximumAnnualGrowth = 0.10;

        private static readonly DateTime Anchor2040 = new DateTime(2040, 1, 1);
        private static readonly DateTime Anchor2050 = new DateTime(2050, 1, 1);

        // Continue the 2040-2050 rate after 2050: approximately -0.392%/yr.
        private static readonly double Post2050AnnualGrowth =
            Math.Log(Target2050Millions / Target2040Millions) /
            ((Anchor2050 - Anchor2040).TotalDays / DaysPerYear);

        public static bool IsChina(TINationState nation)
        {
            if (nation == null)
            {
                return false;
            }

            TINationTemplate template = nation.template;
            if (template == null || template.ISOCodes == null)
            {
                return false;
            }

            // CHN covers the vanilla scenario variants (for example 2026_CHN and CHN).
            for (int i = 0; i < template.ISOCodes.Count; i++)
            {
                if (string.Equals(template.ISOCodes[i], "CHN", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool TryGetAnnualGrowth(
            double currentPopulationMillions,
            DateTime campaignDate,
            out double annualGrowth)
        {
            annualGrowth = 0.0;

            if (double.IsNaN(currentPopulationMillions) ||
                double.IsInfinity(currentPopulationMillions) ||
                currentPopulationMillions <= 0.0)
            {
                return false;
            }

            double targetMillions;
            double yearsRemaining;

            if (campaignDate < Anchor2040)
            {
                targetMillions = Target2040Millions;
                yearsRemaining = (Anchor2040 - campaignDate).TotalDays / DaysPerYear;
            }
            else if (campaignDate < Anchor2050)
            {
                targetMillions = Target2050Millions;
                yearsRemaining = (Anchor2050 - campaignDate).TotalDays / DaysPerYear;
            }
            else
            {
                annualGrowth = Clamp(Post2050AnnualGrowth);
                return true;
            }

            if (yearsRemaining < MinimumYearsRemaining)
            {
                yearsRemaining = MinimumYearsRemaining;
            }

            // Solve for the constant annual rate that reaches the next anchor from
            // the current population. On the intended path this stays at roughly
            // -1.67%/yr through 2040 and -0.39%/yr through 2050, and any deviation
            // from randomness or another mod is gently corrected over the remaining time.
            annualGrowth = Math.Log(targetMillions / currentPopulationMillions) / yearsRemaining;
            annualGrowth = Clamp(annualGrowth);
            return true;
        }

        private static double Clamp(double value)
        {
            if (value < MinimumAnnualGrowth)
            {
                return MinimumAnnualGrowth;
            }

            if (value > MaximumAnnualGrowth)
            {
                return MaximumAnnualGrowth;
            }

            return value;
        }
    }
}
