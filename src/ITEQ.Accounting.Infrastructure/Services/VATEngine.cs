using System;
using System.Collections.Generic;
using System.Linq;
using ITEQ.Accounting.Domain.Entities;

namespace ITEQ.Accounting.Infrastructure.Services
{
    public static class VATEngine
    {
        // Kenya VAT codes: VAT16, ZERO, EXEMPT
        public static decimal CalculateVAT(decimal amount, TaxRate rate, bool isInclusive)
        {
            if (rate == null || rate.Rate == 0) return 0m;
            if (isInclusive)
            {
                // VAT inclusive: VAT = amount - (amount / (1 + rate))
                var vat = amount - (amount / (1 + rate.Rate / 100m));
                return Math.Round(vat, 2, MidpointRounding.AwayFromZero);
            }
            else
            {
                // VAT exclusive: VAT = amount * rate
                var vat = amount * (rate.Rate / 100m);
                return Math.Round(vat, 2, MidpointRounding.AwayFromZero);
            }
        }

        public static decimal CalculateLineTotal(decimal quantity, decimal unitPrice, TaxRate rate, bool isInclusive)
        {
            var subtotal = quantity * unitPrice;
            var vat = CalculateVAT(subtotal, rate, isInclusive);
            return isInclusive ? subtotal : subtotal + vat;
        }

        public static decimal Round(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
