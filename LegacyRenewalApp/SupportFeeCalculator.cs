using System.Text;

namespace LegacyRenewalApp
{
    internal sealed class SupportFeeCalculator
    {
        public SupportFeeResult Calculate(bool includePremiumSupport, string normalizedPlanCode)
        {
            if (!includePremiumSupport)
            {
                return new SupportFeeResult(0m, string.Empty);
            }

            var notes = new StringBuilder("premium support included; ");
            decimal supportFee = normalizedPlanCode switch
            {
                "START" => 250m,
                "PRO" => 400m,
                "ENTERPRISE" => 700m,
                _ => 0m
            };

            return new SupportFeeResult(supportFee, notes.ToString());
        }
    }

    internal readonly struct SupportFeeResult
    {
        public SupportFeeResult(decimal fee, string notesSuffix)
        {
            Fee = fee;
            NotesSuffix = notesSuffix;
        }

        public decimal Fee { get; }

        public string NotesSuffix { get; }
    }
}
