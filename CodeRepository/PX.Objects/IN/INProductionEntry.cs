using System;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated;

namespace PX.Objects.IN
{
	public class INProductionEntry : INRegisterEntryBase
	{
		#region Views
		public
			PXSelect<INRegister,
			Where<INRegister.docType, Equal<INDocType.manufacturing>>>
			Document;

		[PXImport(typeof(INRegister))]
		public
			PXSelect<INTran,
			Where<
				INTran.docType, Equal<INDocType.manufacturing>,
				And<INTran.refNbr, Equal<Current<INRegister.refNbr>>>>>
			transactions;

		[PXCopyPasteHiddenView]
		public
			PXSelect<INTranSplit,
			Where<
				INTranSplit.docType, Equal<INDocType.manufacturing>,
				And<INTranSplit.refNbr, Equal<Current<INTran.refNbr>>,
				And<INTranSplit.lineNbr, Equal<Current<INTran.lineNbr>>>>>>
			splits;

		public PXSetup<INSetup> Setup;

		#endregion

		#region Cache Attached

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXLineNbrAttribute))]
		[PXLineNbr(typeof(INRegister.lineCntr), DecrementOnDelete = false, ReuseGaps = false)]
		protected virtual void _(Events.CacheAttached<INTran.lineNbr> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(PXRestrictorAttribute))]
		[PXRestrictor(typeof(Where<ReasonCode.usage, Equal<ReasonCodeUsages.production>>), Messages.ReasonCodeDoesNotMatch)]
		protected virtual void _(Events.CacheAttached<INTran.reasonCode> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXLineNbrAttribute))]
		[PXLineNbr(typeof(INRegister.lineCntr), DecrementOnDelete = false, ReuseGaps = false)]
		protected virtual void _(Events.CacheAttached<INTranSplit.splitLineNbr> e) { }

		[PXDBBaseCury]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Ext. Cost")]
		[PXFormula(typeof(Mult<INTran.qty, INTran.unitCost>), typeof(SumCalc<INRegister.totalCost>))]
		protected virtual void _(Events.CacheAttached<INTran.tranCost> e) { }
		#endregion

		#region Initialization
		public INProductionEntry()
		{
			if (PXAccess.FeatureInstalled<FeaturesSet.inventory>())
			{
				INSetup record = insetup.Current;
			}
			OpenPeriodAttribute.SetValidatePeriod<INRegister.finPeriodID>(this.Document.Cache, null, PeriodValidation.DefaultSelectUpdate);

			PXFieldDefaulting cancelHandler = (sender, e) =>
			{
				if (!e.Cancel)
					e.NewValue = true;
				e.Cancel = true;
			};
			this.FieldDefaulting.AddHandler<SiteStatusByCostCenter.negAvailQty>(cancelHandler);

			this.Delete.SetVisible(false);
			this.Save.SetVisible(false);
			this.Insert.SetVisible(false);

			PXUIFieldAttribute.SetEnabled(Document.Cache, null, false);
			PXUIFieldAttribute.SetEnabled<INRegister.refNbr>(Document.Cache, null, true);

			transactions.AllowInsert =
				transactions.AllowUpdate =
					transactions.AllowDelete = false;
		}

		public override bool CanClipboardCopyPaste()
		{
			return false;
		}
		#endregion

		#region Event Handlers
		#region INRegister
		protected virtual void _(Events.FieldDefaulting<INRegister, INRegister.docType> e) => e.NewValue = INDocType.Manufacturing;

		protected virtual void _(Events.RowSelected<INRegister> e)
		{
			if (e.Row == null)
				return;

			e.Cache.AllowInsert = false;
			e.Cache.AllowUpdate = false;
			e.Cache.AllowDelete = false;

			LineSplittingExt.lsselect.AllowInsert = false;
			LineSplittingExt.lsselect.AllowUpdate = false;
			LineSplittingExt.lsselect.AllowDelete = false;

			PXUIFieldAttribute.SetVisible<INRegister.controlQty>(e.Cache, e.Row, (bool)insetup.Current.RequireControlTotal);
			PXUIFieldAttribute.SetVisible<INRegister.controlAmount>(e.Cache, e.Row, (bool)insetup.Current.RequireControlTotal);
			PXUIFieldAttribute.SetVisible<INRegister.totalCost>(e.Cache, e.Row, e.Row.Released == true);
		}
		#endregion

		#region INTran
		protected virtual void _(Events.FieldDefaulting<INTran, INTran.docType> e) => e.NewValue = INDocType.Manufacturing;
		protected virtual void _(Events.FieldDefaulting<INTran, INTran.tranType> e) => e.NewValue = INTranType.Issue;

		protected virtual void _(Events.FieldVerifying<INTran, INTran.locationID> e)
		{
			if (Document.Current != null && Document.Current.OrigModule != BatchModule.IN)
				e.Cancel = true;
		}

		protected virtual void _(Events.FieldVerifying<INTran, INTran.lotSerialNbr> e)
		{
			if (Document.Current != null && Document.Current.OrigModule != BatchModule.IN)
				e.Cancel = true;
		}

		protected virtual void _(Events.FieldVerifying<INTran, INTran.inventoryID> e)
		{
			e.Cancel = true;
		}

		protected virtual void _(Events.FieldVerifying<INTranSplit, INTranSplit.inventoryID> e)
		{
			e.Cancel = true;
		}

		protected virtual void _(Events.FieldUpdated<INTran, INTran.lotSerialNbr> e) => DefaultUnitCost(e.Cache, e.Row);
		protected virtual void _(Events.FieldUpdated<INTran, INTran.origRefNbr> e) => DefaultUnitCost(e.Cache, e.Row);

		protected virtual void _(Events.FieldVerifying<INTran, INTran.tranCost> e)
		{
			if (e.Row.TranType != INTranType.Adjustment && e.NewValue is decimal value && value < 0m)
			{
				throw new PXSetPropertyException(e.Row, ErrorMessages.ValueLessThanMin, 0m);
			}
		}

		#endregion

		#region INTranSplit
		protected virtual void _(Events.FieldVerifying<INTranSplit, INTranSplit.locationID> e)
		{
			if (Document.Current != null && Document.Current.OrigModule != BatchModule.IN)
				e.Cancel = true;
		}

		protected virtual void _(Events.FieldVerifying<INTranSplit, INTranSplit.lotSerialNbr> e)
		{
			if (Document.Current != null && Document.Current.OrigModule != BatchModule.IN)
				e.Cancel = true;
		}

		protected virtual void _(Events.RowPersisted<INTranSplit> e)
		{
			//for cluster only. SelectQueries sometimes does not contain all the needed records after failed Save operation
			if (e.TranStatus == PXTranStatus.Aborted && WebConfig.IsClusterEnabled)
				e.Cache.ClearQueryCacheObsolete();
		}
		#endregion
		#endregion

		#region INRegisterEntryBase members
		public override PXSelectBase<INRegister> INRegisterDataMember => Document;
		public override PXSelectBase<INTran> INTranDataMember => transactions;
		public override PXSelectBase<INTran> LSSelectDataMember => LineSplittingExt.lsselect;
		public override PXSelectBase<INTranSplit> INTranSplitDataMember => splits;
		protected override string ScreenID => "IN308000";
		#endregion

		#region LineSplitting
		public LineSplittingExtension LineSplittingExt => FindImplementation<LineSplittingExtension>();

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class LineSplittingExtension : GraphExtensions.INRegisterLineSplittingExtension<INProductionEntry>
		{
			public override void EventHandlerQty(AbstractEvents.IFieldVerifying<INTran, IBqlField, decimal?> e)
			{
				if (e.Row.TranType == INTranType.Adjustment)
				{
					return;
				}

				base.EventHandlerQty(e);
			}

			protected override bool IncludeKitSpecDetail(InventoryItem inventoryItem) => false;
		}
		#endregion

		#region ItemAvailability
		public ItemAvailabilityExtension ItemAvailabilityExt => FindImplementation<ItemAvailabilityExtension>();

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class ItemAvailabilityExtension : GraphExtensions.INRegisterItemAvailabilityExtension<INProductionEntry> { }
		#endregion

		public override void DefaultUnitCost(PXCache cache, INTran tran, bool setZero = false)
		{
			if ((Document.Current != null && Document.Current.OrigModule == INRegister.origModule.PI)
				|| tran?.InventoryID == null)
				return;

			if (tran?.TranType != INTranType.Adjustment)
			{
				base.DefaultUnitCost(cache, tran, setZero);
				return;
			}

			object UnitCost = null;

			InventoryItem item = InventoryItem.PK.Find(this, tran?.InventoryID);

			if (item.ValMethod == INValMethod.Specific && string.IsNullOrEmpty(tran.LotSerialNbr) == false)
			{
				INCostStatus status =
					SelectFrom<INCostStatus>.
					LeftJoin<INLocation>.On<INLocation.locationID.IsEqual<INTran.locationID.FromCurrent>>.
					InnerJoin<INCostSubItemXRef>.On<INCostSubItemXRef.costSubItemID.IsEqual<INCostStatus.costSubItemID>>.
					Where<
						INCostStatus.inventoryID.IsEqual<INTran.inventoryID.FromCurrent>.
						And<INCostSubItemXRef.subItemID.IsEqual<INTran.subItemID.FromCurrent>>.
						And<INCostStatus.lotSerialNbr.IsEqual<INTran.lotSerialNbr.FromCurrent>>.
						And<
							INLocation.isCosted.IsEqual<False>.
							And<INCostStatus.costSiteID.IsEqual<INTran.siteID.FromCurrent>>.
							Or<INCostStatus.costSiteID.IsEqual<INTran.locationID.FromCurrent>>>>.
					View.SelectSingleBound(this, new object[] { tran });
				if (status != null && status.QtyOnHand != 0m)
				{
					UnitCost = PXDBPriceCostAttribute.Round((decimal)(status.TotalCost / status.QtyOnHand));
				}
			}
			else if (item.ValMethod == INValMethod.FIFO && string.IsNullOrEmpty(tran.OrigRefNbr) == false)
			{
				INCostStatus status =
					SelectFrom<INCostStatus>.
					LeftJoin<INLocation>.On<INLocation.locationID.IsEqual<INTran.locationID.FromCurrent>>.
					InnerJoin<INCostSubItemXRef>.On<INCostSubItemXRef.costSubItemID.IsEqual<INCostStatus.costSubItemID>>.
					Where<
						INCostStatus.inventoryID.IsEqual<INTran.inventoryID.FromCurrent>.
						And<INCostSubItemXRef.subItemID.IsEqual<INTran.subItemID.FromCurrent>>.
						And<INCostStatus.receiptNbr.IsEqual<INTran.origRefNbr.FromCurrent>>.
						And<
							INLocation.isCosted.IsEqual<False>.
							And<INCostStatus.costSiteID.IsEqual<INTran.siteID.FromCurrent>>.
							Or<INCostStatus.costSiteID.IsEqual<INTran.locationID.FromCurrent>>>>.
					View.SelectSingleBound(this, new object[] { tran });
				if (status != null && status.QtyOnHand != 0m)
				{
					UnitCost = PXDBPriceCostAttribute.Round((decimal)(status.TotalCost / status.QtyOnHand));
				}
			}
			else
			{
				if (item.ValMethod == INValMethod.Average)
				{
					cache.RaiseFieldDefaulting<INTran.avgCost>(tran, out UnitCost);
				}
				if (UnitCost == null || (decimal)UnitCost == 0m)
				{
					cache.RaiseFieldDefaulting<INTran.unitCost>(tran, out UnitCost);
				}
			}


			decimal? qty = (decimal?)cache.GetValue<INTran.qty>(tran);

			if (UnitCost != null && ((decimal)UnitCost != 0m || setZero || qty < 0m))
			{
				if ((decimal)UnitCost < 0m)
					cache.RaiseFieldDefaulting<INTran.unitCost>(tran, out UnitCost);

				decimal? unitcost = INUnitAttribute.ConvertToBase<INTran.inventoryID>(cache, tran, tran.UOM, (decimal)UnitCost, INPrecision.UNITCOST);

				//suppress trancost recalculation for cost only adjustments
				if (qty == 0m)
				{
					cache.SetValue<INTran.unitCost>(tran, unitcost);
				}
				else
				{
					cache.SetValueExt<INTran.unitCost>(tran, unitcost);
				}
			}
		}
	}
}
