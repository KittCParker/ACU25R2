using PX.Data;

namespace PX.Objects.PR
{
	public class DedBenPrecisionAttribute : PXEventSubscriberAttribute
	{
		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			short? dedBenDecimalPlaces = PRSetupHelper.GetPayrollPreferences(sender.Graph)?.DedBenDecimalPlaces;

			if (dedBenDecimalPlaces != null)
			{
				PXDBDecimalAttribute.SetPrecision(sender, FieldName, dedBenDecimalPlaces);
				PXDecimalAttribute.SetPrecision(sender, FieldName, dedBenDecimalPlaces);
			}
		}
	}
}
