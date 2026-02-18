using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.WorkflowAPI;
using PX.Objects.IN.DAC;
using PX.Objects.PO;
using PX.Objects.SO;
using System;

namespace PX.Objects.IN
{
	public class INItemLotSerialAttributesMaint : PXGraph<INItemLotSerialAttributesMaint, INItemLotSerialAttributesHeader>
	{
		#region Selects
		public SelectFrom<INItemLotSerialAttributesHeader>.
			InnerJoin<INItemLotSerial>.On<INItemLotSerialAttributesHeader.FK.INItemLotSerial>.
			InnerJoin<InventoryItem>.On<INItemLotSerialAttributesHeader.inventoryID.IsEqual<InventoryItem.inventoryID>>.
			View ItemLotSerial;

		public SelectFrom<INItemLotSerialAttributesHeader>.
			Where<INItemLotSerialAttributesHeader.inventoryID.IsEqual<INItemLotSerialAttributesHeader.inventoryID.FromCurrent>.
				And<INItemLotSerialAttributesHeader.lotSerialNbr.IsEqual<INItemLotSerialAttributesHeader.lotSerialNbr.FromCurrent>>>.
			View CurrentItemLotSerial;

		public SelectFrom<INTranSplit>.
			InnerJoin<INTran>.On<INTranSplit.FK.Tran>.
			LeftJoin<POReceipt>.On<INTran.FK.POReceipt>.
			Where<INTranSplit.inventoryID.IsEqual<INItemLotSerialAttributesHeader.inventoryID.FromCurrent>.
				And<INTranSplit.lotSerialNbr.IsEqual<INItemLotSerialAttributesHeader.lotSerialNbr.FromCurrent>>>.
			View History;
		#endregion

		#region DAC's overrides
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[Inventory(typeof(Search2<InventoryItem.inventoryID,
			InnerJoin<INLotSerClass, On<InventoryItem.FK.LotSerialClass>>,
			Where2<Match<Current<AccessInfo.userName>>,
				And<InventoryItem.stkItem, Equal<True>,
				And<INLotSerClass.lotSerTrack, NotEqual<INLotSerTrack.notNumbered>,
				And<INLotSerClass.lotSerAssign, Equal<INLotSerAssign.whenReceived>>>>>>
			), typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr), IsKey = true)]
		protected virtual void _(Events.CacheAttached<INItemLotSerialAttributesHeader.inventoryID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(SearchFor<INItemLotSerialAttributesHeader.lotSerialNbr>
			.In<SelectFrom<INItemLotSerialAttributesHeader>
				.InnerJoin<INItemLotSerial>
				.On<INItemLotSerialAttributesHeader.FK.INItemLotSerial>
				.Where<INItemLotSerialAttributesHeader.inventoryID.IsEqual<INItemLotSerialAttributesHeader.inventoryID.FromCurrent>>>),
			new Type[] { typeof(INItemLotSerialAttributesHeader.lotSerialNbr), typeof(INItemLotSerialAttributesHeader.mfgLotSerialNbr), typeof(INItemLotSerial.qtyOnHand), typeof(INItemLotSerial.qtyAvail), typeof(INItemLotSerial.expireDate) })]
		protected virtual void _(Events.CacheAttached<INItemLotSerialAttributesHeader.lotSerialNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), false)]
		protected virtual void _(Events.CacheAttached<INItemLotSerial.qtyOnHand> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.Visible), false)]
		protected virtual void _(Events.CacheAttached<INItemLotSerial.qtyAvail> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[INTranType.List()]
		[PXUIField(DisplayName = "Tran. Type", Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void _(Events.CacheAttached<INTranSplit.tranType> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Date")]
		protected virtual void _(Events.CacheAttached<INTranSplit.tranDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXSelector(typeof(Search<INRegister.refNbr, Where<INRegister.refNbr, Equal<INTranSplit.refNbr.FromCurrent>, And<INRegister.docType, Equal<INTranSplit.docType.FromCurrent>>>>))]
		protected virtual void _(Events.CacheAttached<INTranSplit.refNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Receipt Nbr.", Visible = true)]
		[PXSelector(typeof(Search<POReceipt.receiptNbr>))]
		protected virtual void _(Events.CacheAttached<INTran.pOReceiptNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Customer", Visible = true)]
		[PXSelector(typeof(CR.BAccount.bAccountID), SubstituteKey = typeof(CR.BAccount.acctCD), DescriptionField = typeof(CR.BAccount.acctName))]
		protected virtual void _(Events.CacheAttached<INTran.bAccountID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Customer Name")]
		protected virtual void _(Events.CacheAttached<CR.BAccount.acctName> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Shipment Nbr.", Visible = true)]
		[PXSelector(typeof(Search<SOShipment.shipmentNbr>))]
		protected virtual void _(Events.CacheAttached<INTran.sOShipmentNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Invoice Nbr.", Visible = true)]
		[PXSelector(typeof(Search<SOInvoice.refNbr>))]
		protected virtual void _(Events.CacheAttached<INTran.aRRefNbr> e) { }
		#endregion

		public INItemLotSerialAttributesMaint()
		{
			Insert.SetEnabled(false);
			Insert.SetVisible(false);
			Delete.SetEnabled(false);
			Delete.SetVisible(false);
			CopyPaste.SetEnabled(false);
			CopyPaste.SetVisible(false);
			ItemLotSerial.Cache.AllowInsert = ItemLotSerial.Cache.AllowDelete = false;
			History.Cache.AllowInsert = History.Cache.AllowDelete = History.Cache.AllowUpdate = false;
		}

		#region Side Panel
		public sealed override void Configure(PXScreenConfiguration config) => Configure(config.GetScreenConfigurationContext<INItemLotSerialAttributesMaint, INItemLotSerialAttributesHeader>());
		protected static void Configure(WorkflowContext<INItemLotSerialAttributesMaint, INItemLotSerialAttributesHeader> context)
		{
			context
				.AddScreenConfigurationFor(screen =>
					screen.WithActions(actions =>
						actions.AddNew("ShowInventorySummary", configAction =>
						configAction
							.DisplayName("Inventory Summary")
							.IsSidePanelScreen(sidePanelAction =>
								sidePanelAction
									.NavigateToScreen<InventorySummaryEnq>()
									.WithIcon("business")
									.WithAssignments(assignment =>
										assignment.Add<InventorySummaryEnqFilter.inventoryID>(c => c.SetFromField<INItemLotSerialAttributesHeader.inventoryID>())
									)
							)
						)
					)
				);
		}
		#endregion

		protected virtual void _(Events.RowSelected<INItemLotSerialAttributesHeader> e)
		{
			if (e.Row == null) return;

			var inventoryItem = InventoryItem.PK.Find(this, e.Row.InventoryID);
			var lotSerClass = INLotSerClass.PK.Find(this, inventoryItem?.LotSerClassID);
			var useLotSerSpecificDetails = lotSerClass?.UseLotSerSpecificDetails == true;

			PXUIFieldAttribute.SetEnabled<INItemLotSerialAttributesHeader.descr>(ItemLotSerial.Cache, null, useLotSerSpecificDetails);
			PXUIFieldAttribute.SetEnabled<INItemLotSerialAttributesHeader.salesPrice>(ItemLotSerial.Cache, null, useLotSerSpecificDetails);
			PXUIFieldAttribute.SetEnabled<INItemLotSerialAttributesHeader.recPrice>(ItemLotSerial.Cache, null, useLotSerSpecificDetails);
		}
	}
}
