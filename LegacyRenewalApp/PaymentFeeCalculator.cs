using System;

namespace LegacyRenewalApp
{
    internal sealed class PaymentFeeCalculator
    {
        public PaymentFeeResult Calculate(string normalizedPaymentMethod, decimal subtotalAfterDiscount, decimal supportFee)
        {
            decimal taxablePreTaxBase = subtotalAfterDiscount + supportFee;
            string notesSuffix;

            decimal paymentFee = normalizedPaymentMethod switch
            {
                "CARD" => taxablePreTaxBase * 0.02m,
                "BANK_TRANSFER" => taxablePreTaxBase * 0.01m,
                "PAYPAL" => taxablePreTaxBase * 0.035m,
                "INVOICE" => 0m,
                _ => throw new ArgumentException("Unsupported payment method")
            };

            notesSuffix = normalizedPaymentMethod switch
            {
                "CARD" => "card payment fee; ",
                "BANK_TRANSFER" => "bank transfer fee; ",
                "PAYPAL" => "paypal fee; ",
                "INVOICE" => "invoice payment; ",
                _ => string.Empty
            };

            return new PaymentFeeResult(paymentFee, notesSuffix);
        }
    }

    internal readonly struct PaymentFeeResult
    {
        public PaymentFeeResult(decimal fee, string notesSuffix)
        {
            Fee = fee;
            NotesSuffix = notesSuffix;
        }

        public decimal Fee { get; }

        public string NotesSuffix { get; }
    }
}
