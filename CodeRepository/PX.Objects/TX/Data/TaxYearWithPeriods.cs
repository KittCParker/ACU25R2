using System.Collections.Generic;

namespace PX.Objects.TX.Data
{
	public class TaxYearWithPeriods<TTaxYear, TTaxPeriod>
		where TTaxYear : TaxYear
		where TTaxPeriod : TaxPeriod
	{
		public TTaxYear TaxYear { get; set; }

		public List<TTaxPeriod> TaxPeriods { get; set; }

		public TaxYearWithPeriods()
		{
			TaxPeriods = new List<TTaxPeriod>();
		}
	}
}
