using PX.Data;
using PX.Objects.AP;
using PX.Objects.AP.InvoiceRecognition;
using PX.Objects.AP.InvoiceRecognition.DAC;
using PX.Objects.CS;
using PX.Objects.CR;
using PX.Objects.IN;
using PX.Objects.PO;
using System.Collections;
using PX.Common;
using System.Collections.Generic;
using System.Linq;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Subcontracts.AP.CacheExtensions;
using APRecognizedTranPMExt = PX.Objects.PM.CacheExtensions.APRecognizedTranExt;
using PX.CloudServices.DAC;
using System;

namespace PX.Objects.CN.Subcontracts.AP.GraphExtensions
{
	public class LinkRecognizedLineCNExtension : PXGraphExtension<LinkRecognizedLineExtension, APInvoiceRecognitionEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.construction>()
				&& PXAccess.FeatureInstalled<FeaturesSet.projectRelatedDocumentsRecognition>();

		#region Views

		public PXFilter<LinkSubcontractLineFilter> linkSubcontractLineFilter;

		[PXCopyPasteHiddenView]
		public SelectFrom<POLineS>.
			LeftJoin<POOrder>.
				On<POLineS.orderNbr.IsEqual<POOrder.orderNbr>.
					And<POLineS.orderType.IsEqual<POOrder.orderType>>.
					And<POLineS.orderType.IsEqual<POOrderType.regularSubcontract>>>.
			View linkSubcontractTran;

		public virtual IEnumerable LinkSubcontractTran()
		{
			var filter = linkSubcontractLineFilter.Current;
			return GetAvailableSubcontractLines(Base.Transactions.Current, filter?.POOrderNbr, filter?.InventoryID, filter?.UOM);
		}

		#endregion Views

		#region Actions

		public PXAction<APRecognizedInvoice> linkSubcontractLine;

		[PXUIField(DisplayName = "Link Subcontract", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Select, FieldClass = nameof(FeaturesSet.Construction), Visible = true)]
		[PXLookupButton]
		[APMigrationModeDependentActionRestriction(
					restrictInMigrationMode: true,
					restrictForRegularDocumentInMigrationMode: true,
					restrictForUnreleasedMigratedDocumentInNormalMode: true)]
		public virtual IEnumerable LinkSubcontractLine(PXAdapter adapter)
		{
			if (!ValidateLinkLine())
				return adapter.Get();

			Base.Transactions.Cache.ClearQueryCache();
			WebDialogResult res;

			if ((res = linkSubcontractLineFilter.AskExt(
					(graph, view) =>
					{
						PopulateFilterValues();
						ClearResults();
					}, true
				)) != WebDialogResult.None)
			{
				if (res == WebDialogResult.Yes && linkSubcontractTran.Cache.Updated.Count() > 0)
				{
					APRecognizedTran tranToUpdate = (APRecognizedTran)Base.Transactions.Cache.CreateCopy(Base.Transactions.Current);
					tranToUpdate = Base1.ClearAPTranReferences(tranToUpdate);

					foreach (POLineS order in linkSubcontractTran.Cache.Updated)
					{
						if (order.Selected == true)
						{
							Base1.LinkToOrder(tranToUpdate, order);
							break;
						}
					}

					Base.Transactions.Cache.Update(tranToUpdate);
				}
			}

			return adapter.Get();
		}

		#endregion

		#region Event Handlers

		protected void _(Events.RowSelected<APRecognizedInvoice> e)
		{
			if (e.Row == null)
			{
				return;
			}

			linkSubcontractLine.SetEnabled(e.Row.DocType == APDocType.Invoice && e.Row.VendorID != null && e.Row.VendorLocationID != null &&
				e.Row.RecognitionStatus.IsNotIn(RecognizedRecordStatusListAttribute.Processed, RecognizedRecordStatusListAttribute.PendingRecognition));
		}

		protected virtual void _(Events.RowSelected<APRecognizedTran> e)
		{
			if (e.Row == null) return;

			PXUIFieldAttribute.SetEnabled<ApTranExt.subcontractLineNbr>(e.Cache, e.Row, false);
		}

		protected virtual void _(Events.FieldSelecting<APRecognizedTran, APRecognizedTran.recognizedPONumber> args)
		{
			if (IsSubcontract(args.Row))
				args.ReturnValue = null;
		}

		protected virtual void _(Events.FieldSelecting<APRecognizedTran, APRecognizedTranPMExt.recognizedPOLineNbr> args)
		{
			if (IsSubcontract(args.Row))
				args.ReturnValue = null;
		}

		protected virtual void _(Events.FieldSelecting<APRecognizedTran, APRecognizedTran.pONumberJson> args)
		{
			if (IsSubcontract(args.Row))
				args.ReturnValue = null;
		}

		#endregion

		#region Methods

		private void PopulateFilterValues()
		{
			linkSubcontractLineFilter.Current.InventoryID = Base.Transactions.Current?.InventoryID;
			linkSubcontractLineFilter.Current.UOM = Base.Transactions.Current.UOM;
			linkSubcontractLineFilter.Current.POOrderNbr = null;
		}

		private void ClearResults()
		{
			linkSubcontractTran.View.Clear();
			linkSubcontractTran.Cache.Clear();
			linkSubcontractTran.Cache.ClearQueryCache();
		}

		protected virtual List<PXResult<POLineS, POOrder>> GetAvailableSubcontractLines(APRecognizedTran currentRecognizedTran, string pONbr, int? inventoryID, string uOM)
		{
			var result = new List<PXResult<POLineS, POOrder>>();

			if (currentRecognizedTran == null)
				return result;

			var usedPOAccrual = GetUsedPoAccrual(currentRecognizedTran);

			var poTypes = new[] { POOrderType.RegularSubcontract };

			var linkedLineOrders = Base1.GetLinkedOrdersLines(pONbr, inventoryID, uOM, Base.Document.Current?.VendorLocationID, poTypes)
				.Where(l => !usedPOAccrual.Value.Contains(l));

			foreach (var res in linkedLineOrders)
			{

				if (linkSubcontractTran.Cache.GetStatus((POLineS)res) != PXEntryStatus.Updated &&
					((POLineS)res).CompareReferenceKey(currentRecognizedTran))
				{
					linkSubcontractTran.Cache.SetValue<POLineS.selected>((POLineS)res, true);
					linkSubcontractTran.Cache.SetStatus((POLineS)res, PXEntryStatus.Updated);
				}
				result.Add(new PXResult<POLineS, POOrder>(res.GetItem<POLineS>(), res.GetItem<POOrder>()));
			}

			return result;
		}

		public delegate string[] GetAutoLinkAllowedOrdersTypesDelegate(Location location);
		/// Overrides <seealso cref="LinkRecognizedLineExtension.GetAutoLinkAllowedOrderTypes(Location)"/>
		[PXOverride]
		public string[] GetAutoLinkAllowedOrderTypes(Location location,
			GetAutoLinkAllowedOrdersTypesDelegate base_GetAutoLinkAllowedOrderTypes) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			var result = new List<string> { POOrderType.RegularSubcontract };

			if(location.VAllowAPBillBeforeReceipt == true)
			{
				result.AddRange(new POOrderType.ListAttribute().ValueLabelDic.Keys.ToList());
			}

			return result.ToArray();
		}

		public delegate void LinkToOrderDelegate(APRecognizedTran apTran, POLineS order);
		/// Overrides <seealso cref="LinkRecognizedLineExtension.LinkToOrder(APRecognizedTran, POLineS)"/>
		[PXOverride]
		public void LinkToOrder(APRecognizedTran apTran, POLineS order,
			LinkToOrderDelegate base_LinkToOrder) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			if (order.OrderType == POOrderType.RegularSubcontract)
			{
				var inventoryItem = InventoryItem.PK.Find(Base, apTran.InventoryID);
				if (inventoryItem?.NonStockReceipt == true)
					return;
				apTran.UOM = order.UOM;
			}

			base_LinkToOrder(apTran, order);
		}

		protected virtual bool ValidateLinkLine()
		{
			if (Base.Transactions.Current is not { TranType: APDocType.Invoice })
				return false;

			var inventoryItem = InventoryItem.PK.Find(Base, Base.Transactions.Current.InventoryID);
			if (inventoryItem == null) return true;

			if (inventoryItem.NonStockReceipt == true)
			{
				var message = PXMessages.LocalizeNoPrefix(Descriptor.Messages.CannotLinkSubcontractLine);
				PXUIFieldAttribute.SetWarning<APTran.inventoryID>(Base.Transactions.Cache, Base.Transactions.Current, message);
				return false;
			}

			return true;
		}

		protected virtual bool IsSubcontract(APTran apTran)
		{
			return apTran?.POOrderType == POOrderType.RegularSubcontract;
		}

		private Lazy<POAccrualSet> GetUsedPoAccrual(APRecognizedTran currentRecognizedTran)
		{
			var usedPOAccrual = new Lazy<POAccrualSet>(() =>
			{
				var r = new POAccrualSet(
				Base.Transactions.Select().RowCast<APRecognizedTran>(),
				Base.Document.Current?.DocType == APDocType.Prepayment
					? (IEqualityComparer<APTran>)new POLineComparer()
					: new POAccrualComparer());
				r.Remove(currentRecognizedTran);
				return r;
			});

			return usedPOAccrual;
		}

		#endregion

	}
}
