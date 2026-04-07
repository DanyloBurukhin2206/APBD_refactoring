using System.Text;

namespace LegacyRenewalApp
{
    internal sealed class RenewalDiscountCalculator
    {
        public RenewalDiscountResult Calculate(
            Customer customer,
            SubscriptionPlan plan,
            int seatCount,
            bool useLoyaltyPoints,
            decimal baseAmount)
        {
            var notes = new StringBuilder();
            decimal discountAmount = 0m;

            ApplySegmentDiscount(customer, plan, baseAmount, ref discountAmount, notes);
            ApplyTenureDiscount(customer, baseAmount, ref discountAmount, notes);
            ApplyVolumeDiscount(seatCount, baseAmount, ref discountAmount, notes);
            ApplyLoyaltyPointsDiscount(customer, useLoyaltyPoints, ref discountAmount, notes);

            decimal subtotalAfterDiscount = baseAmount - discountAmount;
            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                notes.Append("minimum discounted subtotal applied; ");
            }

            return new RenewalDiscountResult(discountAmount, subtotalAfterDiscount, notes.ToString());
        }

        private static void ApplySegmentDiscount(
            Customer customer,
            SubscriptionPlan plan,
            decimal baseAmount,
            ref decimal discountAmount,
            StringBuilder notes)
        {
            switch (customer.Segment)
            {
                case "Silver":
                    discountAmount += baseAmount * 0.05m;
                    notes.Append("silver discount; ");
                    break;
                case "Gold":
                    discountAmount += baseAmount * 0.10m;
                    notes.Append("gold discount; ");
                    break;
                case "Platinum":
                    discountAmount += baseAmount * 0.15m;
                    notes.Append("platinum discount; ");
                    break;
                default:
                    if (customer.Segment == "Education" && plan.IsEducationEligible)
                    {
                        discountAmount += baseAmount * 0.20m;
                        notes.Append("education discount; ");
                    }

                    break;
            }
        }

        private static void ApplyTenureDiscount(Customer customer, decimal baseAmount, ref decimal discountAmount, StringBuilder notes)
        {
            if (customer.YearsWithCompany >= 5)
            {
                discountAmount += baseAmount * 0.07m;
                notes.Append("long-term loyalty discount; ");
            }
            else if (customer.YearsWithCompany >= 2)
            {
                discountAmount += baseAmount * 0.03m;
                notes.Append("basic loyalty discount; ");
            }
        }

        private static void ApplyVolumeDiscount(int seatCount, decimal baseAmount, ref decimal discountAmount, StringBuilder notes)
        {
            if (seatCount >= 50)
            {
                discountAmount += baseAmount * 0.12m;
                notes.Append("large team discount; ");
            }
            else if (seatCount >= 20)
            {
                discountAmount += baseAmount * 0.08m;
                notes.Append("medium team discount; ");
            }
            else if (seatCount >= 10)
            {
                discountAmount += baseAmount * 0.04m;
                notes.Append("small team discount; ");
            }
        }

        private static void ApplyLoyaltyPointsDiscount(
            Customer customer,
            bool useLoyaltyPoints,
            ref decimal discountAmount,
            StringBuilder notes)
        {
            if (!useLoyaltyPoints || customer.LoyaltyPoints <= 0)
            {
                return;
            }

            int pointsToUse = customer.LoyaltyPoints > 200 ? 200 : customer.LoyaltyPoints;
            discountAmount += pointsToUse;
            notes.Append($"loyalty points used: {pointsToUse}; ");
        }
    }

    internal readonly struct RenewalDiscountResult
    {
        public RenewalDiscountResult(decimal discountAmount, decimal subtotalAfterDiscount, string notes)
        {
            DiscountAmount = discountAmount;
            SubtotalAfterDiscount = subtotalAfterDiscount;
            Notes = notes;
        }

        public decimal DiscountAmount { get; }

        public decimal SubtotalAfterDiscount { get; }

        public string Notes { get; }
    }
}
