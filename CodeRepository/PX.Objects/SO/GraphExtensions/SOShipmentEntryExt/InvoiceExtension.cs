using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.Common.Extensions;
using PX.SM;
using ShipmentActions = PX.Objects.SO.SOShipmentEntryActionsAttribute;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	/// <summary>
	/// An extension of the <see cref="SOShipmentEntry"/> graph that contains elements related to invoice creation.
	/// </summary>
	[PXProtectedAccess(typeof(SOShipmentEntry))]
	public abstract class InvoiceExtension : PXGraphExtension<SOShipmentEntry>
	{
		public PXAction<SOShipment> createInvoice;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = ShipmentActions.Messages.CreateInvoice, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable CreateInvoice(PXAdapter adapter)
		{
			var shipments = adapter.Get<SOShipment>().ToList();
			var adapterSlice = (adapter.MassProcess, adapter.AllowRedirect, adapter.QuickProcessFlow);
			var redirectRequired = !Base.IsImport;
			if (!adapter.Arguments.TryGetValue(nameof(SOShipmentFilter.InvoiceDate), out object invoiceDate) || invoiceDate == null)
				invoiceDate = Base.Accessinfo.BusinessDate;

			Base.Save.Press();

			PXLongOperation.StartOperation(this, delegate ()
			{
				var shipmentEntry = PXGraph.CreateInstance<SOShipmentEntry>();
				var shipmentExtension = shipmentEntry.GetExtension<InvoiceExtension>();
				var invoiceEntry = PXGraph.CreateInstance<SOInvoiceEntry>();

				InvoiceList createdInvoices = new ShipmentInvoices(shipmentEntry);

				PXProcessing<SOShipment>.ProcessRecords(shipments, adapterSlice.MassProcess,
					processRecordBy: shipment =>
					{
						shipmentEntry.SelectTimeStamp();
						invoiceEntry.SelectTimeStamp();

						shipmentExtension.InvoiceShipment(invoiceEntry, shipment, (DateTime)invoiceDate, createdInvoices, adapterSlice.QuickProcessFlow);

					},
					// shipment is updated and saved somewhere in InvoiceShipment method
					actualizeRecordBy: shipment => shipmentEntry.Document.Cache.RestoreCopy(shipment, SOShipment.PK.Find(shipmentEntry, shipment)));

				invoiceEntry.CompleteProcessingImpl(createdInvoices);

				if (adapterSlice.AllowRedirect && !adapterSlice.MassProcess && redirectRequired && createdInvoices.Count > 0)
				{
					using (new PXTimeStampScope(null))
					{
						ARInvoice firstInvoice = createdInvoices[0];
						invoiceEntry = PXGraph.CreateInstance<SOInvoiceEntry>();

						invoiceEntry.Document.Current = invoiceEntry.Document.Search<ARInvoice.docType, ARInvoice.refNbr>(firstInvoice.DocType, firstInvoice.RefNbr, firstInvoice.DocType);
						throw new PXRedirectRequiredException(invoiceEntry, "Invoice");
					}
				}
			});

			return shipments;
		}

		public PXAction<SOShipment> createDropshipInvoice;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = ShipmentActions.Messages.CreateDropshipInvoice, Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable CreateDropshipInvoice(PXAdapter adapter)
		{
			var list = adapter.Get<SOShipment>().ToList();
			var adapterSlice = (adapter.MassProcess, adapter.Arguments);

			PXLongOperation.StartOperation(this, delegate ()
			{
				var shipmentEntry = PXGraph.CreateInstance<SOShipmentEntry>();
				InvoiceList createdInvoices = new ShipmentInvoices(shipmentEntry);

				InvoiceReceipt(adapterSlice.Arguments, list, createdInvoices, adapterSlice.MassProcess);

				if (adapterSlice.MassProcess) // shipment is updated and saved somewhere in InvoiceReceipt method
					list.ForEach(sh => shipmentEntry.Document.Cache.RestoreCopy(sh, SOShipment.PK.Find(shipmentEntry, shipmentEntry.Document.Current)));

				if (!adapterSlice.MassProcess && createdInvoices.Count > 0)
				{
					using (new PXTimeStampScope(null))
					{
						var invoiceEntry = PXGraph.CreateInstance<SOInvoiceEntry>();
						invoiceEntry.Document.Current = createdInvoices[0];
						throw new PXRedirectRequiredException(invoiceEntry, "Invoice");
					}
				}
			});

			return list;
		}

		public virtual void InvoiceShipment(SOInvoiceEntry docgraph, SOShipment shiporder, DateTime invoiceDate, InvoiceList list, PXQuickProcess.ActionFlow quickProcessFlow)
		{
			Base.Clear();

			Base.Document.Current = Base.Document.Search<SOShipment.shipmentNbr>(shiporder.ShipmentNbr);
			if (WorkflowAction.HasWorkflowActionEnabled(Base, nameof(createInvoice), Base.Document.Current) == false)
			{
				throw new PXInvalidOperationException(Messages.ActionNotAvailableInCurrentState,
					createInvoice.GetCaption(), Base.Document.Cache.GetRowDescription(Base.Document.Current));
			}

			Base.Document.Current.Status = shiporder.Status;

			Base.Document.Cache.MarkUpdated(Base.Document.Current, assertError: true);

			using (PXTransactionScope ts = new PXTransactionScope())
			{
				Base.Save.Press();

				foreach (PXResult<SOOrderShipment, SOOrder, CurrencyInfo, SOAddress, SOContact, SOOrderType> order in PXSelectJoin<SOOrderShipment,
					InnerJoin<SOOrder, On<SOOrder.orderType, Equal<SOOrderShipment.orderType>, And<SOOrder.orderNbr, Equal<SOOrderShipment.orderNbr>>>,
					InnerJoin<CurrencyInfo, On<CurrencyInfo.curyInfoID, Equal<SOOrder.curyInfoID>>,
					InnerJoin<SOAddress, On<SOAddress.addressID, Equal<SOOrder.billAddressID>>,
					InnerJoin<SOContact, On<SOContact.contactID, Equal<SOOrder.billContactID>>,
					InnerJoin<SOOrderType, On<SOOrderType.orderType, Equal<SOOrder.orderType>>,
					InnerJoin<SOOrderTypeOperation,
								 On<SOOrderTypeOperation.orderType, Equal<SOOrderType.orderType>,
										And<SOOrderTypeOperation.operation, Equal<SOOrderType.defaultOperation>>>>>>>>>,
					Where<SOOrderShipment.shipmentType, Equal<Current<SOShipment.shipmentType>>,
						And<SOOrderShipment.shipmentNbr, Equal<Current<SOShipment.shipmentNbr>>,
						And<SOOrderShipment.invoiceNbr, IsNull>>>>.Select(Base))
				{
					((SOOrderShipment)order).BillShipmentSeparately = shiporder.BillSeparately;

					docgraph.Clear();
					docgraph.Clear(PXClearOption.ClearQueriesOnly);
					docgraph.ARSetup.Current.RequireControlTotal = false;

					var shipmentInvoices = list as ShipmentInvoices;
					if (shipmentInvoices != null)
					{
						var orderType = SOOrderType.PK.Find(Base, ((SOOrder)order).OrderType);
						var docType = docgraph.GetInvoiceDocType(orderType, ((SOOrder)order), ((SOOrderShipment)order).Operation);
						var subList = new InvoiceList(docgraph);
						subList.AddRange(shipmentInvoices.GetInvoices(docType));
						int oldCount = subList.Count;
						docgraph.InvoiceOrder(new InvoiceOrderArgs(order)
						{
							InvoiceDate = invoiceDate,
							Customer = Base.customer.Current,
							List = subList,
							QuickProcessFlow = quickProcessFlow,
							OptimizeExternalTaxCalc = true
						});

						if (subList.Count > oldCount)
							list.Add(subList[oldCount], subList[oldCount], (CM.Extensions.CurrencyInfo)subList[oldCount][typeof(CM.Extensions.CurrencyInfo)]);
					}
					else
						docgraph.InvoiceOrder(new InvoiceOrderArgs(order)
						{
							InvoiceDate = invoiceDate,
							Customer = Base.customer.Current,
							List = list,
							QuickProcessFlow = quickProcessFlow,
							OptimizeExternalTaxCalc = true
						});
				}
				ts.Complete();
			}
		}

		public static void InvoiceReceipt(Dictionary<string, object> parameters, List<SOShipment> list, InvoiceList created, bool isMassProcess = false)
		{
			SOShipmentEntry docgraph = PXGraph.CreateInstance<SOShipmentEntry>();
			SOInvoiceEntry invoiceEntry = PXGraph.CreateInstance<SOInvoiceEntry>();

			list.Sort((x, y) => { return (x.ShipmentNbr).CompareTo(y.ShipmentNbr); });

			PXProcessing<SOShipment>.ProcessRecords(list, isMassProcess,
				processRecordBy: poreceipt =>
				{
					invoiceEntry.Clear();
					invoiceEntry.Clear(PXClearOption.ClearQueriesOnly);
					invoiceEntry.ARSetup.Current.RequireControlTotal = false;

					char[] a = typeof(SOShipmentFilter.invoiceDate).Name.ToCharArray();
					a[0] = char.ToUpper(a[0]);
					object invoiceDate;
					if (!parameters.TryGetValue(new string(a), out invoiceDate))
					{
						invoiceDate = invoiceEntry.Accessinfo.BusinessDate;
					}

					foreach (PXResult<SOOrderShipment, SOOrder, CurrencyInfo, SOAddress, SOContact> res in PXSelectJoin<SOOrderShipment,
					InnerJoin<SOOrder, On<SOOrder.orderType, Equal<SOOrderShipment.orderType>, And<SOOrder.orderNbr, Equal<SOOrderShipment.orderNbr>>>,
					InnerJoin<CurrencyInfo, On<CurrencyInfo.curyInfoID, Equal<SOOrder.curyInfoID>>,
					InnerJoin<SOAddress, On<SOAddress.addressID, Equal<SOOrder.billAddressID>>,
					InnerJoin<SOContact, On<SOContact.contactID, Equal<SOOrder.billContactID>>>>>>,
					Where<SOOrderShipment.shipmentType, Equal<SOShipmentType.dropShip>,
						And<SOOrderShipment.shipmentNbr, Equal<Required<SOOrderShipment.shipmentNbr>>,
						And<SOOrderShipment.invoiceNbr, IsNull>>>>.Select(docgraph, poreceipt.ShipmentNbr))
					{
						SOOrderShipment shipment = res;
						shipment.BillShipmentSeparately = poreceipt.BillSeparately;
						SOOrder order = res;
						PXResult<SOOrderShipment, SOOrder, CurrencyInfo, SOAddress, SOContact> record =
							new PXResult<SOOrderShipment, SOOrder, CurrencyInfo, SOAddress, SOContact>(shipment, order, (CurrencyInfo)res, (SOAddress)res, (SOContact)res);

						PXResultset<SOShipLine, SOLine> details = new PXResultset<SOShipLine, SOLine>();
						details.AddRange(docgraph.CollectDropshipDetails(shipment));

						var shipmentInvoices = created as ShipmentInvoices;
						if (shipmentInvoices != null)
						{
							var orderType = SOOrderType.PK.Find(docgraph, order.OrderType);
							var docType = invoiceEntry.GetInvoiceDocType(orderType, order, shipment.Operation);

							var subList = new InvoiceList(docgraph);
							subList.AddRange(shipmentInvoices.GetInvoices(docType));
							int oldCount = subList.Count;

							invoiceEntry.InvoiceOrder(new InvoiceOrderArgs(record)
							{
								InvoiceDate = (DateTime)invoiceDate,
								Details = details,
								List = subList,
								OptimizeExternalTaxCalc = true
							});

							if (subList.Count > oldCount)
								created.Add(subList[oldCount], subList[oldCount], (CM.Extensions.CurrencyInfo)subList[oldCount][typeof(CM.Extensions.CurrencyInfo)]);
						}
						else
							invoiceEntry.InvoiceOrder(new InvoiceOrderArgs(record)
							{
								InvoiceDate = (DateTime)invoiceDate,
								Details = details,
								List = created,
								OptimizeExternalTaxCalc = true
							});

						if (invoiceEntry.Caches.ContainsKey(typeof(SOOrder)) && PXTimeStampScope.GetPersisted(invoiceEntry.Caches[typeof(SOOrder)], order) != null)
							PXTimeStampScope.PutPersisted(invoiceEntry.Caches[typeof(SOOrder)], order, invoiceEntry.TimeStamp);
					}
				});
			invoiceEntry.CompleteProcessingImpl(created);
		}
	}
}
