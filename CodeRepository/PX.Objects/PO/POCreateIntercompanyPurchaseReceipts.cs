using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.Common;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.SO;

namespace PX.Objects.PO
{
	[TableAndChartDashboardType]
	public class POCreateIntercompanySalesOrder : PXGraph<POCreateIntercompanySalesOrder>
	{
		public PXCancel<SOForPurchaseReceiptFilter> Cancel;
		public PXFilter<SOForPurchaseReceiptFilter> Filter;
		public PXSetup<POSetup> POSetup;
		public PXSetup<INSetup> INSetup;
		public PXSelectReadonly<SOOrder, Where<True, Equal<False>>> Order;

		private readonly string IntercompanyPONbrFieldName = $"{nameof(SOOrder)}__{nameof(SOOrder.IntercompanyPONbr)}";

		[PXFilterable]
		[PXVirtualDAC]
		public PXFilteredProcessingOrderBy<SOShipment, SOForPurchaseReceiptFilter, OrderBy<Asc<SOShipment.shipmentNbr>>> Documents;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.interBranch>() && PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXDefault(POOrderType.RegularOrder)]
		protected virtual void _(Events.CacheAttached<SOOrder.intercompanyPOType> eventArgs)
		{
		}

		public POCreateIntercompanySalesOrder()
		{
			POSetup posetup = POSetup.Current;
			INSetup insetup = INSetup.Current;

			Documents.SetSelected<SOShipment.selected>();
			Documents.SetProcessCaption(Messages.Process);
			Documents.SetProcessAllCaption(Messages.ProcessAll);

			PXUIFieldAttribute.SetDisplayName<SOShipment.customerID>(Documents.Cache, SO.Messages.PurchasingCompany);
			PXUIFieldAttribute.SetDisplayName<SOOrder.branchID>(Order.Cache, SO.Messages.SellingCompany);
			PXUIFieldAttribute.SetDisplayName<SOOrder.intercompanyPONbr>(Order.Cache, SO.Messages.IntercompanyPONbr);

			PXUIFieldAttribute.SetVisible<SOShipment.workgroupID>(Documents.Cache, null, false);
			PXUIFieldAttribute.SetVisible<SOShipment.shipmentWeight>(Documents.Cache, null, false);
			PXUIFieldAttribute.SetVisible<SOShipment.shipmentVolume>(Documents.Cache, null, false);
			PXUIFieldAttribute.SetVisible<SOShipment.packageCount>(Documents.Cache, null, false);
			PXUIFieldAttribute.SetVisible<SOShipment.packageWeight>(Documents.Cache, null, false);
			PXUIFieldAttribute.SetVisible<SOShipment.status>(Documents.Cache, null, false);
			PXUIFieldAttribute.SetEnabled<SOShipment.excluded>(Documents.Cache, null, PXLongOperation.GetStatus(this.UID) == PXLongRunStatus.NotExists);
		}

		public override void InitCacheMapping(Dictionary<Type, Type> map)
		{
			base.InitCacheMapping(map);

			this.Caches.AddCacheMapping(typeof(BAccount), typeof(BAccount));
		}

		protected virtual IEnumerable documents()
		{
			var list = new PXDelegateResult();
			int totalRows = 0;
			bool filtersContainNonDBField = false, sortsContainNonDBField = false;

			if (Filter.Current != null)
			{
				string[] sortColumns = GetSortColumns(out sortsContainNonDBField, out var newDescendings);
				PXFilterRow[] filters = GetFilters(out filtersContainNonDBField);
				int startRow = filtersContainNonDBField || sortsContainNonDBField ? 0 : PXView.StartRow;
				int maximumRows = filtersContainNonDBField || sortsContainNonDBField ? 0 : PXView.MaximumRows;
				using (new PXReadBranchRestrictedScope())
				{
					var shipments =
							new PXSelectJoinGroupBy<SOShipment,
								InnerJoin<SOOrderShipment, On<SOOrderShipment.FK.Shipment>,
								InnerJoin<SOOrder, On<SOOrderShipment.FK.Order>,
								InnerJoin<Branch, On<Branch.branchID, Equal<SOOrder.branchID>>,
								InnerJoin<BAccount, On<BAccount.bAccountID, Equal<Branch.bAccountID>,
									And<BAccount.isBranch, Equal<True>>>,
								LeftJoin<POReceipt, On<Where2<POReceipt.FK.IntercompanyShipment,
									And<POReceipt.canceled, Equal<False>>>>>>>>>,
									Where2<Where<SOShipment.shipDate, LessEqual<Current<SOForPurchaseReceiptFilter.docDate>>,
											Or<Current<SOForPurchaseReceiptFilter.docDate>, IsNull>>,
										And2<Where<SOShipment.customerID, Equal<Current<SOForPurchaseReceiptFilter.purchasingCompany>>,
											Or<Current<SOForPurchaseReceiptFilter.purchasingCompany>, IsNull>>,
										And2<Where<BAccount.bAccountID, Equal<Current<SOForPurchaseReceiptFilter.sellingCompany>>,
											Or<Current<SOForPurchaseReceiptFilter.sellingCompany>, IsNull>>,
										And<SOShipment.shipmentType, Equal<SOShipmentType.issue>, And<SOShipment.operation, Equal<SOOperation.issue>,
										And<POReceipt.intercompanyShipmentNbr, IsNull, And<SOShipment.isIntercompany, Equal<True>,
										And<SOShipment.excludeFromIntercompanyProc, Equal<False>,
										And<SOShipment.confirmed, Equal<True>>>>>>>>>>,
								Aggregate<GroupBy<SOShipment.shipmentNbr, GroupBy<SOShipment.shipmentType, Count<SOOrder.intercompanyPONbr>>>>>(this).View
							.Select(PXView.Currents, PXView.Parameters, PXView.Searches, sortColumns, newDescendings,
							filters, ref startRow, maximumRows, ref totalRows);

					foreach (PXResult<SOShipment, SOOrderShipment, SOOrder, Branch, BAccount, POReceipt> shipment in shipments)
					{
						SOShipment soShipment = PXResult.Unwrap<SOShipment>(shipment);
						SOShipment cached = (SOShipment)Documents.Cache.Locate(soShipment);
						if (cached == null)
						{
							Documents.Cache.SetStatus(soShipment, PXEntryStatus.Held);
						}
						else
						{
							soShipment.Selected = cached.Selected;
							soShipment.Excluded = cached.Excluded;
						}

						if (shipment.RowCount != 1)
						{
							SOOrder order = shipment;
							order.IntercompanyPONbr = null;
						}

						list.Add(shipment);
					}
				}
			}

			if (!filtersContainNonDBField && !sortsContainNonDBField)
			{
				PXView.StartRow = 0;
			}

			return CreateDelegateResult(list, totalRows, filtersContainNonDBField, sortsContainNonDBField);
		}

		protected virtual PXDelegateResult CreateDelegateResult(PXDelegateResult delegateResult,
			int totalRows, bool filtersContainNonDBField, bool sortsContainNonDBField)
		{
			delegateResult.IsResultFiltered = !filtersContainNonDBField;
			delegateResult.IsResultTruncated = totalRows > delegateResult.Count;
			delegateResult.IsResultSorted = !sortsContainNonDBField && !PXView.ReverseOrder;

			return delegateResult;
		}

		protected virtual string[] GetSortColumns(out bool sortsContainNonDBField, out bool[] newDescendings)
		{
			int indexOfField = Array.FindIndex(PXView.SortColumns, c =>
								c.Equals(IntercompanyPONbrFieldName, StringComparison.OrdinalIgnoreCase));
			if (indexOfField == -1)
			{
				newDescendings = PXView.Descendings.ToArray();
				sortsContainNonDBField = false;
				return PXView.SortColumns.ToArray();
			}

			sortsContainNonDBField = true;
			List<string> newSorts = new List<string>();
			List<bool> newDescendingsList = new List<bool>();
			for(int i = 0; i < PXView.SortColumns.Length; i++)
			{
				if (i == indexOfField) continue;
				newSorts.Add(PXView.SortColumns[i]);
				newDescendingsList.Add(PXView.Descendings[i]);
			}
			newDescendings = newDescendingsList.ToArray();
			return newSorts.ToArray();
		}

		protected virtual PXFilterRow[] GetFilters(out bool filtersContainNonDbField)
		{
			List<PXFilterRow> newFilters = new List<PXFilterRow>();
			foreach (PXFilterRow filter in PXView.Filters)
			{
				if (filter.DataField.Equals(IntercompanyPONbrFieldName, StringComparison.OrdinalIgnoreCase)) continue;

				newFilters.Add(filter);
			}
			filtersContainNonDbField = newFilters.Count != PXView.Filters.Length;
			return newFilters.ToArray();
		}

		#region Event Handlers
		public virtual void _(Events.RowSelected<SOForPurchaseReceiptFilter> e)
		{
			SOForPurchaseReceiptFilter filter = e.Row;
			Documents.SetProcessDelegate(itemsList => GeneratePurchaseReceipt(itemsList, filter));
		}

		public virtual void _(Events.RowUpdated<SOForPurchaseReceiptFilter> e)
		{
			SOForPurchaseReceiptFilter row = e.Row;
			SOForPurchaseReceiptFilter oldRow = e.OldRow;
			if (row != null && oldRow != null && !Filter.Cache.ObjectsEqual<SOForPurchaseReceiptFilter.docDate, SOForPurchaseReceiptFilter.purchasingCompany, SOForPurchaseReceiptFilter.sellingCompany>(row, oldRow))
			{
				Documents.Cache.Clear();
				Documents.Cache.ClearQueryCache();
			}
		}

		public virtual void _(Events.FieldDefaulting<SOForPurchaseReceiptFilter, SOForPurchaseReceiptFilter.purchasingCompany> e)
		{
			SOForPurchaseReceiptFilter filter = e.Row;
			if (filter == null) return;

			Branch branchExtendedToCustomer = PXSelectJoin<Branch,
				InnerJoin<BAccountR, On<BAccountR.bAccountID, Equal<Branch.bAccountID>>,
				InnerJoin<Customer, On<Customer.bAccountID, Equal<BAccountR.bAccountID>>>>,
				Where<Branch.branchID, Equal<Required<Branch.branchID>>>>.SelectSingleBound(this, null, Accessinfo.BranchID);

			if (branchExtendedToCustomer != null)
			{
				e.NewValue = branchExtendedToCustomer.BAccountID;
				e.Cancel = true;
			}
		}
		#endregion

		#region Processing
		public static void GeneratePurchaseReceipt(List<SOShipment> itemsList, SOForPurchaseReceiptFilter filter)
		{
			if (filter == null)
				return;

			SOCreatePurchaseReceiptProcess processingGraph = PXGraph.CreateInstance<SOCreatePurchaseReceiptProcess>();
			processingGraph.GeneratePurchaseReceiptsFromShipment(itemsList, filter);
		}
		#endregion

		public PXAction<SOForPurchaseReceiptFilter> viewSODocument;

		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXEditDetailButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntry)]
		public virtual IEnumerable ViewSODocument(PXAdapter adapter)
		{
			SOShipment doc = Documents.Current;
			SOForPurchaseReceiptFilter filter = Filter.Current;
			if (doc != null && filter != null)
			{
				SOShipmentEntry shipmentEntry = PXGraph.CreateInstance<SOShipmentEntry>();
				shipmentEntry.Document.Current = SOShipment.PK.Find(shipmentEntry, doc.ShipmentNbr, PKFindOptions.IncludeDirty);
				PXRedirectHelper.TryRedirect(shipmentEntry, PXRedirectHelper.WindowMode.NewWindow);
			}
			return Filter.Select();
		}

		public PXAction<POForSalesOrderFilter> viewPOReceipt;

		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXEditDetailButton(ImageKey = PX.Web.UI.Sprite.Main.DataEntry)]
		public virtual IEnumerable ViewPOReceipt(PXAdapter adapter)
		{
			SOShipment doc = Documents.Current;
			if (doc != null)
			{
				POReceiptEntry receiptEntry = PXGraph.CreateInstance<POReceiptEntry>();
				receiptEntry.Document.Current = POReceipt.PK.Find(receiptEntry, POReceiptType.POReceipt, doc.IntercompanyPOReceiptNbr, PKFindOptions.IncludeDirty);
				PXRedirectHelper.TryRedirect(receiptEntry, PXRedirectHelper.WindowMode.NewWindow);
			}
			return Filter.Select();
		}

		public override bool IsDirty { get { return false; } }
	}

	public class SOCreatePurchaseReceiptProcess : PXGraph<SOCreatePurchaseReceiptProcess>
	{
		public virtual void GeneratePurchaseReceiptsFromShipment(List<SOShipment> shipmentList, SOForPurchaseReceiptFilter filter)
		{
			var shipmentEntry = PXGraph.CreateInstance<SOShipmentEntry>();

			foreach (SOShipment shipment in shipmentList)
			{
				SetProcessingResult(GeneratePurchaseReceiptFromShipment(shipmentEntry, shipment, filter));
			}
		}

		public virtual ProcessingResult GeneratePurchaseReceiptFromShipment(SOShipmentEntry shipmentEntry, SOShipment shipment, SOForPurchaseReceiptFilter filter)
		{
			ProcessingResult result = new ProcessingResult();
			PXFilteredProcessing<SOShipment, SOForPurchaseReceiptFilter>.SetCurrentItem(shipment);

			shipmentEntry.Clear();
			if (shipment.Excluded == true)
			{
				shipmentEntry.Document.Current = shipmentEntry.Document.Search<SOShipment.shipmentNbr>(shipment.ShipmentNbr);
				try
				{
					shipmentEntry.Document.Current.ExcludeFromIntercompanyProc = true;
					shipmentEntry.Document.UpdateCurrent();
					shipmentEntry.Save.Press();
				}
				catch (Exception ex)
				{
					result.AddErrorMessage(ex.Message);
				}
				return result;
			}

			List<PXResult<SOShipLine, SOLine>> shipLines =
				SelectFrom<SOShipLine>
					.InnerJoin<SOLine>.On<SOShipLine.FK.OrderLine>
					.Where<SOShipLine.FK.Shipment.SameAsCurrent>
					.View.SelectMultiBound(this, new object[] { shipment }).AsEnumerable()
					.Cast<PXResult<SOShipLine, SOLine>>()
					.ToList();
			
			try
			{
				var ext = shipmentEntry.GetExtension<SO.GraphExtensions.SOShipmentEntryExt.Intercompany>();
				POReceipt generatedPR = ext.GenerateIntercompanyPOReceipt(shipment, shipLines, filter.PutReceiptsOnHold, null);
			
				shipment.IntercompanyPOReceiptNbr = generatedPR.ReceiptNbr;
				result = ProcessingResult.CreateSuccess(generatedPR);
				result.AddMessage(PXErrorLevel.RowInfo, SO.Messages.PRCreatedSuccessfully, generatedPR.ReceiptNbr);
			}
			catch (Exception ex)
			{
				result.AddErrorMessage(ex.Message);
			}

			return result;
		}

		private static void SetProcessingResult(ProcessingResult result)
		{
			if (!result.IsSuccess)
			{
				PXFilteredProcessing<SOShipment, SOForPurchaseReceiptFilter>.SetError(result.GeneralMessage);
			}
			else if (result.HasWarning)
			{
				PXFilteredProcessing<SOShipment, SOForPurchaseReceiptFilter>.SetWarning(result.GeneralMessage);
			}
			else
			{
				PXFilteredProcessing<SOShipment, SOForPurchaseReceiptFilter>.SetProcessed();
				PXFilteredProcessing<SOShipment, SOForPurchaseReceiptFilter>.SetInfo(result.GeneralMessage);
			}
		}
	}
}
