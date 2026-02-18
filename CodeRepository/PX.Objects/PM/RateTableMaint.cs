using PX.Data;

namespace PX.Objects.PM
{
	public class RateTableMaint : PXGraph<RateTableMaint>, ICaptionable
	{
		public PXSelect<PMRateTable> RateTables;
		public PXSavePerRow<PMRateTable> Save;
		public PXCancel<PMRateTable> Cancel;

		// Hide entity description in graph header for modern UI.
		public string Caption() => string.Empty;

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Rate Table Code", Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<PMRateTable.rateTableID> e) { }
	}
}
