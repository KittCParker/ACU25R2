using PX.Data;

namespace PX.Objects.PM
{
	public class RateTypeMaint : PXGraph<RateTypeMaint>, ICaptionable
	{
		// Hide entity description in graph header for modern UI.
		public string Caption() => string.Empty;

		public PXSelect<PMRateType> RateTypes;
		public PXSavePerRow<PMRateType> Save;
		public PXCancel<PMRateType> Cancel;
	}
}
