using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN.DAC;
using PX.Objects.IN.Interfaces;

namespace PX.Objects.IN.GraphExtensions.INIssueEntryExt
{
	public class LotSerialAttributeExt : LotSerialGraphExtBase<INIssueEntry>, ICopyLotSerialAttributesExt<INRegisterItemLotSerialAttributesHeader>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		#region Views

		[PXCopyPasteHiddenView]
		public
			SelectFrom<INRegisterItemLotSerialAttributesHeader>
			.Where<INRegisterItemLotSerialAttributesHeader.docType.IsEqual<INTranSplit.docType.FromCurrent.NoDefault>
				.And<INRegisterItemLotSerialAttributesHeader.refNbr.IsEqual<INTranSplit.refNbr.FromCurrent.NoDefault>>
				.And<INRegisterItemLotSerialAttributesHeader.inventoryID.IsEqual<INTranSplit.inventoryID.FromCurrent.NoDefault>>
				.And<INRegisterItemLotSerialAttributesHeader.lotSerialNbr.IsEqual<INTranSplit.lotSerialNbr.FromCurrent.NoDefault>>>
			.View lotSerialAttributesHeader;

		#endregion

		#region Overrides

		public PXSelectBase<INRegisterItemLotSerialAttributesHeader> GetAttributesHeaderView()
			=> lotSerialAttributesHeader;

		#endregion
	}
}
