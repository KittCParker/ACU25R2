using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN.DAC;

namespace PX.Objects.IN.GraphExtensions.ItemLotSerialAttributesMaintExt
{
	public class LotSerialAttributeExt : LotSerialAttributesGridExt<INItemLotSerialAttributesMaint, INItemLotSerialAttributesHeader>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		#region Views
		public SelectFrom<INItemLotSerialAttribute>.
			Where<INItemLotSerialAttribute.inventoryID.IsEqual<INItemLotSerialAttributesHeader.inventoryID.FromCurrent>.
				And<INItemLotSerialAttribute.isActive.IsEqual<True>>>.
			OrderBy<INItemLotSerialAttribute.sortOrder.Asc>.
			View lotSerialAttributes;
		#endregion

		protected virtual void _(Events.RowPersisting<INItemLotSerialAttributesHeader> e)
		{
			if (e.Operation.Command().IsNotIn(PXDBOperation.Insert, PXDBOperation.Update) || e.Row == null)
				return;

			VerifyRequiredAttributes(e.Row);
		}

		public override PXSelectBase<INItemLotSerialAttributesHeader> GetAttributesHeaderView()
			=> Base.CurrentItemLotSerial;

		protected override INItemLotSerialAttributesHeader GetAttributesHeader(int? inventoryID, string lotSerialNbr, bool insert)
			=> GetAttributesHeaderView().Select();
	}
}
