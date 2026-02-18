using PX.Data;
using PX.Payroll.Data;

namespace PX.Objects.PR
{
	public class TaxSplitWageTypeListAttribute : PXIntListAttribute, IPXRowSelectedSubscriber
	{
		private static int[] _DefaultValues = new int[] { TaxSplitWageType.Tips, TaxSplitWageType.Others };
		private static string[] _DefaultLabels = new string[] { Messages.Tips, Messages.NotTips };

		[InjectDependency]
		protected IPayrollSettingsCache SettingsCache { get; set; }

		public TaxSplitWageTypeListAttribute() : base(
			new int[] { TaxSplitWageType.Tips, TaxSplitWageType.Others },
			new string[] { Messages.Tips, Messages.NotTips })
		{
		}

		public void RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			PRPayment currentPayment = (PRPayment)sender.Graph.Caches[typeof(PRPayment)].Current;
			if (currentPayment != null)
			{
				if (currentPayment.CountryID == LocationConstants.USCountryCode)
				{
					_AllowedValues = SettingsCache.GetUSWageTypeValues();
					_AllowedLabels = SettingsCache.GetUSWageTypeLabels();
				}
				else
				{
					_AllowedValues = _DefaultValues;
					_AllowedLabels = _DefaultLabels;
				}
			}
		}
	}
}
