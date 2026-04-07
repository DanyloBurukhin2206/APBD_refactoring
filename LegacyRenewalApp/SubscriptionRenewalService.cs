using System;
using System.Text;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ISubscriptionPlanRepository _planRepository;
        private readonly IBillingGateway _billingGateway;
        private readonly RenewalDiscountCalculator _discountCalculator;
        private readonly SupportFeeCalculator _supportFeeCalculator;
        private readonly PaymentFeeCalculator _paymentFeeCalculator;
        private readonly TaxCalculator _taxCalculator;
        private readonly RenewalInvoiceBuilder _invoiceBuilder;

        public SubscriptionRenewalService()
            : this(
                new CustomerRepository(),
                new SubscriptionPlanRepository(),
                new LegacyBillingGatewayAdapter(),
                new RenewalDiscountCalculator(),
                new SupportFeeCalculator(),
                new PaymentFeeCalculator(),
                new TaxCalculator(),
                new RenewalInvoiceBuilder())
        {
        }

        internal SubscriptionRenewalService(
            ICustomerRepository customerRepository,
            ISubscriptionPlanRepository planRepository,
            IBillingGateway billingGateway,
            RenewalDiscountCalculator discountCalculator,
            SupportFeeCalculator supportFeeCalculator,
            PaymentFeeCalculator paymentFeeCalculator,
            TaxCalculator taxCalculator,
            RenewalInvoiceBuilder invoiceBuilder)
        {
            _customerRepository = customerRepository ?? throw new ArgumentNullException(nameof(customerRepository));
            _planRepository = planRepository ?? throw new ArgumentNullException(nameof(planRepository));
            _billingGateway = billingGateway ?? throw new ArgumentNullException(nameof(billingGateway));
            _discountCalculator = discountCalculator ?? throw new ArgumentNullException(nameof(discountCalculator));
            _supportFeeCalculator = supportFeeCalculator ?? throw new ArgumentNullException(nameof(supportFeeCalculator));
            _paymentFeeCalculator = paymentFeeCalculator ?? throw new ArgumentNullException(nameof(paymentFeeCalculator));
            _taxCalculator = taxCalculator ?? throw new ArgumentNullException(nameof(taxCalculator));
            _invoiceBuilder = invoiceBuilder ?? throw new ArgumentNullException(nameof(invoiceBuilder));
        }

        public RenewalInvoice CreateRenewalInvoice(
            int customerId,
            string planCode,
            int seatCount,
            string paymentMethod,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            var (normalizedPlanCode, normalizedPaymentMethod) = RenewalInputValidator.ValidateAndNormalize(
                customerId,
                planCode,
                seatCount,
                paymentMethod);

            var customer = _customerRepository.GetById(customerId);
            var plan = _planRepository.GetByCode(normalizedPlanCode);

            if (!customer.IsActive)
            {
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");
            }

            decimal baseAmount = (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;

            RenewalDiscountResult discountResult = _discountCalculator.Calculate(
                customer,
                plan,
                seatCount,
                useLoyaltyPoints,
                baseAmount);

            var notes = new StringBuilder(discountResult.Notes);

            SupportFeeResult supportResult = _supportFeeCalculator.Calculate(includePremiumSupport, normalizedPlanCode);
            notes.Append(supportResult.NotesSuffix);

            PaymentFeeResult paymentResult = _paymentFeeCalculator.Calculate(
                normalizedPaymentMethod,
                discountResult.SubtotalAfterDiscount,
                supportResult.Fee);
            notes.Append(paymentResult.NotesSuffix);

            decimal taxBase = discountResult.SubtotalAfterDiscount + supportResult.Fee + paymentResult.Fee;
            decimal taxAmount = _taxCalculator.CalculateTaxAmount(customer.Country, taxBase);
            decimal finalAmount = taxBase + taxAmount;

            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                notes.Append("minimum invoice amount applied; ");
            }

            RenewalInvoice invoice = _invoiceBuilder.Build(
                customerId,
                normalizedPlanCode,
                normalizedPaymentMethod,
                seatCount,
                customer.FullName,
                baseAmount,
                discountResult.DiscountAmount,
                discountResult.SubtotalAfterDiscount,
                supportResult.Fee,
                paymentResult.Fee,
                taxAmount,
                finalAmount,
                notes.ToString());

            _billingGateway.SaveInvoice(invoice);

            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                const string subject = "Subscription renewal invoice";
                string body =
                    $"Hello {customer.FullName}, your renewal for plan {normalizedPlanCode} " +
                    $"has been prepared. Final amount: {invoice.FinalAmount:F2}.";

                _billingGateway.SendEmail(customer.Email, subject, body);
            }

            return invoice;
        }
    }
}
