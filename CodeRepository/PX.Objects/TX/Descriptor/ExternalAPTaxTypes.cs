using PX.Data;

namespace PX.Objects.TX
{
	public class ExternalAPTaxTypes : PXStringListAttribute
	{
		public const string Sales = TaxProvider.APTaxType.Sales;
		public const string Use = TaxProvider.APTaxType.Use;
		public ExternalAPTaxTypes()
			: base(
			new string[] { Sales, Use },
			new string[] { Messages.APTaxCalcAsSales, Messages.APTaxCalcAsUse })
		{ }
	}
}
