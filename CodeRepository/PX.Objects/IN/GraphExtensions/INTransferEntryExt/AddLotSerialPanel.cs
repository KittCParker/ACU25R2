using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;

namespace PX.Objects.IN.GraphExtensions.INTransferEntryExt
{
	public class AddLotSerialPanelExt : INRegisterAddLotSerialPanelExtBase<INTransferEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		public override void Initialize()
		{
			base.Initialize();

			LotSerialNbrResult.WhereAnd<Where<INItemLotSerialAttributesHeaderSelected.siteID.IsEqual<INRegister.siteID.FromCurrent.NoDefault>>>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Warehouse", Visible = false, Visibility = PXUIVisibility.Invisible)]
		protected virtual void _(Events.CacheAttached<INItemLotSerialAttributesHeaderSelected.siteID> e) { }
	}
}
