using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Api;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.Common;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.SO.Models;
using PX.Objects.SO.Services;
using PX.SM;
using ShipmentActions = PX.Objects.SO.SOShipmentEntryActionsAttribute;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	/// <summary>
	/// An extension of the <see cref="SOShipmentEntry"/> graph that provides you
	/// with the inventory update operations as well as with extension points for these operations.
	/// The extension includes the logic related to only the <see cref="SOShipment"/> entity.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class UpdateInventoryExtension : PXGraphExtension<SOShipmentEntry>
	{
		public PXAction<SOShipment> updateIN;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = ShipmentActions.Messages.PostInvoiceToIN, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		protected virtual IEnumerable UpdateIN(PXAdapter adapter, List<SOShipment> shipmentList = null)
		{
			List<SOShipment> shipments = shipmentList ?? adapter.Get<SOShipment>().ToList();
			var (massProcess, quickProcessFlow) = (adapter.MassProcess, adapter.QuickProcessFlow);

			if (!Base.UnattendedMode && NeedWarningShipNotInvoicedUpdateIN(Base, Base.sosetup.Current, shipments, true))
			{
				WebDialogResult result = Base.Document.View.Ask(Base.Document.Current, GL.Messages.Confirmation, Messages.ShipNotInvoicedUpdateIN, MessageButtons.YesNo, MessageIcon.Question);
				if (result != WebDialogResult.Yes)
				{
					return shipments;
				}
			}

			Base.Save.Press();

			PXLongOperation.StartOperation(this, delegate ()
			{
				var shipmentEntry = PXGraph.CreateInstance<SOShipmentEntry>();
				var factory = new INRegisterEntryFactory(shipmentEntry);
				var createdINDocs = new DocumentList<INRegister>(shipmentEntry);

				PXProcessing<SOShipment>.ProcessRecords(shipments, massProcess,
					processRecordBy: shipment => shipmentEntry.GetExtension<UpdateInventoryExtension>().PostShipment(factory, shipment, createdINDocs),
					actualizeRecordBy: shipment => shipmentEntry.Document.Cache.RestoreCopy(shipment, SOShipment.PK.Find(shipmentEntry, shipment)));

				if (shipmentEntry.sosetup.Current.AutoReleaseIN == true && createdINDocs.Count > 0 && createdINDocs[0].Hold == false)
				{
					INDocumentRelease.ReleaseDoc(createdINDocs, false, processFlow: quickProcessFlow);
				}

				if (createdINDocs.Count == 1 && quickProcessFlow != PXQuickProcess.ActionFlow.NoFlow)
				{
					INDocumentRelease.RedirectTo(createdINDocs[0]);
				}
			});

			return shipments;
		}

		public static bool NeedWarningShipNotInvoicedUpdateIN(PXGraph graph, SOSetup setup, IEnumerable<SOShipment> shipments, bool validateEachShipmentLine = false)
		{
			bool IsNotBillable(SOShipment shipment) =>
				shipment.Confirmed == true &&
				shipment.UnbilledOrderCntr == 0 &&
				shipment.BilledOrderCntr == 0 &&
				shipment.ReleasedOrderCntr == 0;

			if (setup.UseShipDateForInvoiceDate != true)
			{
				bool shippedNotInvoicedIsDisabled = false;
				if (validateEachShipmentLine)
				{
					foreach (SOShipment shipment in shipments)
					{
						SOShipLine shipLineWithOrderTypeWithDisbledShippedNotInvoiced = SelectFrom<SOShipLine>.
							InnerJoin<SOOrderType>.On<SOOrderType.orderType.IsEqual<SOShipLine.origOrderType>.
								And<SOOrderType.aRDocType.IsNotEqual<ARDocType.noUpdate>>.
								And<SOOrderType.requireShipping.IsEqual<True>>.
								And<SOOrderType.useShippedNotInvoiced.IsEqual<False>>>.
							Where<SOShipLine.shipmentNbr.IsEqual<@P.AsString>>.View.SelectSingleBound(graph, null, shipment.ShipmentNbr);

						if (shipLineWithOrderTypeWithDisbledShippedNotInvoiced != null)
						{
							shippedNotInvoicedIsDisabled = true;
							break;
						}
					}
				}
				else
				{
					SOOrderType orderTypeWithDisbledShippedNotInvoiced =
						SelectFrom<SOOrderType>.
						Where<SOOrderType.active.IsEqual<True>.
							And<SOOrderType.aRDocType.IsNotEqual<ARDocType.noUpdate>>.
							And<SOOrderType.requireShipping.IsEqual<True>>.
							And<SOOrderType.useShippedNotInvoiced.IsEqual<False>>>.
						View.SelectSingleBound(graph, null);

					if (orderTypeWithDisbledShippedNotInvoiced != null)
					{
						shippedNotInvoicedIsDisabled = true;
					}
				}

				if (shippedNotInvoicedIsDisabled)
				{
					return shipments.Any(shipment => shipment.Status == SOShipmentStatus.Confirmed && !IsNotBillable(shipment));
				}
			}

			return false;
		}

		public virtual void PostShipment(INRegisterEntryFactory factory, SOShipment shiporder, DocumentList<INRegister> list)
		{
			Base.Clear();
			INRegisterEntryBase docgraph = factory.GetOrCreateINRegisterEntry(shiporder);

			Base.Document.Current = Base.Document.Search<SOShipment.shipmentNbr>(shiporder.ShipmentNbr);
			if (WorkflowAction.HasWorkflowActionEnabled(Base, g => g.GetExtension<UpdateInventoryExtension>().updateIN, Base.Document.Current) == false)
			{
				throw new PXInvalidOperationException(Messages.ActionNotAvailableInCurrentState,
					updateIN.GetCaption(), Base.Document.Cache.GetRowDescription(Base.Document.Current));
			}

			Base.Document.Current.Status = shiporder.Status;
			Base.Document.Cache.MarkUpdated(Base.Document.Current, assertError: true);
			Base.Document.Cache.IsDirty = true;

			using (PXTransactionScope ts = new PXTransactionScope())
			{
				SetSuppressWorkflowOnUpdateIN();

				foreach (var args in GetPostShipmentArgs(shiporder, docgraph, list))
				{
					PostShipment(args);
				}
				ts.Complete();
			}
		}

		public virtual void PostShipment(PostShipmentArgs args)
		{
			INRegisterEntryBase docgraph = args.INRegisterEntry;
			DocumentList<INRegister> list = args.Documents;
			ARInvoice invoice = args.Invoice;

			try
			{
				var reattachedPlans = new List<INItemPlan>();
				using (docgraph.TranSplitPlanExt.ReleaseModeScope())
				{
					docgraph.RowPersisted.AddHandler<INTran>(ShipmentINTranRowPersisted);

					GL.Branch branch =
						PXSelectJoin<GL.Branch,
						InnerJoin<INSite, On<INSite.branchID, Equal<GL.Branch.branchID>>>,
						Where<INSite.siteID, Equal<Current<SOShipment.siteID>>>>.
						SelectSingleBound(Base, null); //TODO: Need review INRegister Branch and SOShipment SiteID/DestinationSiteID AC-55773

					if (!Base.Document.Cache.IsDirty)
					{
						Base.Clear();
						docgraph.Clear();

						Base.Document.Current = Base.Document.Search<SOShipment.shipmentNbr>(args.ShipmentNbr);
					}

					docgraph.insetup.Current.HoldEntry = false;
					docgraph.insetup.Current.RequireControlTotal = false;

					bool needInsertNewDoc = false;
					INRegister newdoc =
						list.Find<INRegister.srcDocType, INRegister.srcRefNbr>(args.ShipmentType, args.ShipmentNbr)
						?? new INRegister();

					if (newdoc.RefNbr != null)
					{
						docgraph.INRegisterDataMember.Current = PXSelect<INRegister>.Search<INRegister.docType, INRegister.refNbr>(docgraph, newdoc.DocType, newdoc.RefNbr);
						if (docgraph.INRegisterDataMember.Current != null && docgraph.INRegisterDataMember.Current.SrcRefNbr == null) //Non-db fields cannot be restored after .Clear()
						{
							docgraph.INRegisterDataMember.Current.SrcDocType = args.ShipmentType;
							docgraph.INRegisterDataMember.Current.SrcRefNbr = args.ShipmentNbr;
						}
					}
					else
					{
						newdoc.BranchID = (args.ShipmentType == SOShipmentType.Transfer) ? branch.BranchID : (invoice?.BranchID ?? args.DefaultBranchID);
						newdoc.DocType = args.ShipmentType;
						newdoc.SiteID = args.SiteID;
						newdoc.ToSiteID = Base.Document.Current.DestinationSiteID;
						if (newdoc.DocType == SOShipmentType.Transfer)
						{
							newdoc.TransferType = INTransferType.TwoStep;
						}
						if (invoice == null)
						{
							newdoc.TranDate = args.ShipDate;
						}
						else
						{
							newdoc.TranDate = invoice.DocDate;
							newdoc.FinPeriodID = invoice.FinPeriodID;
						}
						newdoc.OrigModule = GL.BatchModule.SO;
						newdoc.SrcDocType = args.ShipmentType;
						newdoc.SrcRefNbr = args.ShipmentNbr;

						needInsertNewDoc = true; // IN Doc will be inserted only if IN Transactions are actually created to prevent unneeded validations
					}

					SOShipLine prev_line = null;
					INTran newline = null;

					Dictionary<long?, List<INItemPlan>> demand = new Dictionary<long?, List<INItemPlan>>();

					(var shipLinesForDemandCommand, var shipLinesForDemandParameters) = GetShipLinesForDemandCommandAndParameters(args);
					PXView shipLinesForDemand = new PXView(Base, false, shipLinesForDemandCommand);
					foreach (PXResult<SOShipLine> res in shipLinesForDemand.SelectMulti(shipLinesForDemandParameters))
					{
						SOShipLineSplit split = PXResult.Unwrap<SOShipLineSplit>(res);
						INItemPlan plan = PXResult.Unwrap<INItemPlan>(res);

						demand.Ensure(split.PlanID, () => new List<INItemPlan>()).Add(plan);
					}

					(var shipLinesToPostCommand, var shipLinesToPostParameters) = GetShipLinesToPostShipmentCommandAndParameters(args);
					PXView shipLinesToPost = new PXView(Base, false, shipLinesToPostCommand);
					foreach (PXResult<SOShipLine> res in shipLinesToPost.SelectMulti(shipLinesToPostParameters))
					{
						SOShipLine line = res;
						SOShipLineSplit split = PXResult.Unwrap<SOShipLineSplit>(res);
						INItemPlan plan = PXResult.Unwrap<INItemPlan>(res);
						INPlanType plantype = INPlanType.PK.Find(Base, plan.PlanType) ?? new INPlanType();
						ARTran artran = PXResult.Unwrap<ARTran>(res);
						SOShipLineSplit splitcopy = PXCache<SOShipLineSplit>.CreateCopy(split);

						//TODO: Temporary solution. Review when AC-80210 is fixed
						if (args.ShipmentNbr != Constants.NoShipmentNbr && args.ShipmentType != SOShipmentType.DropShip && args.Confirmed != true ||
							line.Confirmed != true ||
							line.IsUnassigned == true ||
							split.LineType == SOLineType.Inventory && split.IsStockItem == true && split.Confirmed != true)
						{
							throw new PXException(Messages.UnableToProcessUnconfirmedShipment, args.ShipmentNbr);
						}

						//avoid ReadItem()
						if (plan.PlanID != null)
						{
							Base.Caches<INItemPlan>().SetStatus(plan, PXEntryStatus.Notchanged);
						}

						bool shipableSplit = split.IsStockItem == true && split.Qty != 0m;
						bool reattachExistingPlan = false;
						if (plantype.DeleteOnEvent == true || !shipableSplit)
						{
							if (!shipableSplit)
							{
								Base.Caches<INItemPlan>().Delete(plan);
							}
							else
							{
								reattachExistingPlan = true;
							}

							Base.Caches<SOShipLineSplit>().MarkUpdated(split, assertError: true);
							split = Base.Caches<SOShipLineSplit>().Locate(split);
							if (split != null)
							{
								split.PlanID = null;
								split.Released = true;
							}

							Base.Caches<SOShipLineSplit>().IsDirty = true;

							if (!shipableSplit)
							{
								continue;
							}
						}
						else if (string.IsNullOrEmpty(plantype.ReplanOnEvent) == false)
						{
							plan = PXCache<INItemPlan>.CreateCopy(plan);
							plan.PlanType = plantype.ReplanOnEvent;
							Base.Caches<INItemPlan>().Update(plan);

							Base.Caches<SOShipLineSplit>().MarkUpdated(split, assertError: true);
							Base.Caches<SOShipLineSplit>().IsDirty = true;
						}

						if (split.IsStockItem == true &&
							(Base.Caches<SOShipLine>().ObjectsEqual(prev_line, line) == false ||
								line.InventoryID != split.InventoryID ||
								line.TaskID != null && line.LocationID != split.LocationID))
						{
							if (needInsertNewDoc)
							{
								docgraph.INRegisterDataMember.Insert(newdoc);
								needInsertNewDoc = false;
							}
							line.Released = true;
							Base.Caches<SOShipLine>().MarkUpdated(line, assertError: true);
							Base.Caches<SOShipLine>().IsDirty = true;

							newline = new INTran
							{
								DocType = newdoc.DocType
							};

							SetINTranFromShipLine(newline, args, branch, res);

							docgraph.CostCenterDispatcherExt?.SetInventorySource(newline);

							PXFieldDefaulting cancelDefaulting = (c, e) => { e.Cancel = true; e.NewValue = null; };
							docgraph.FieldDefaulting.AddHandler<INTran.locationID>(cancelDefaulting);
							try
							{
								newline = docgraph.LSSelectDataMember.Insert(newline);
							}
							finally
							{
								docgraph.FieldDefaulting.RemoveHandler<INTran.locationID>(cancelDefaulting);
							}
						}

						prev_line = line;

						INTranSplit newsplit = INTranSplit.FromINTran(newline);
						newsplit.SplitLineNbr = null;
						newsplit.SubItemID = split.SubItemID;
						newsplit.LocationID = split.LocationID;
						newsplit.LotSerialNbr = split.LotSerialNbr;
						newsplit.ExpireDate = split.ExpireDate;
						newsplit.UOM = split.UOM;
						newsplit.Qty = split.Qty;
						newsplit.BaseQty = null;
						if (line.ShipmentType == SOShipmentType.Transfer)
						{
							newsplit.TransferType = INTransferType.TwoStep;
						}
						if (reattachExistingPlan)
						{
							newsplit.PlanID = plan.PlanID;
							reattachedPlans.Add(plan);
						}

						PXParentAttribute.SetParent(docgraph.INTranSplitDataMember.Cache, newsplit, typeof(INTran), newline);

						newsplit = docgraph.INTranSplitDataMember.Insert(newsplit);

						if (splitcopy.PlanID != null && demand.TryGetValue(splitcopy.PlanID, out List<INItemPlan> demandPlans))
						{
							SplitDemandAndAssignSupply(args, line, splitcopy, newsplit, demandPlans);
						}

						if (line.InventoryID == split.InventoryID)
						{
							INTran copy = PXCache<INTran>.CreateCopy(newline);

							docgraph.LSSelectDataMember.Cache.SetValueExt<INTran.tranCost>(newline, newline.Qty * newline.UnitCost);

							bool sameUom = string.Equals(newline.UOM, artran.UOM, StringComparison.OrdinalIgnoreCase);
							bool signMismatch = artran.DrCr == DrCr.Credit && artran.SOOrderLineOperation == SOOperation.Receipt
								|| artran.DrCr == DrCr.Debit && artran.SOOrderLineOperation == SOOperation.Issue;
							newline.TranAmt = (signMismatch ? -artran.TranAmt : artran.TranAmt) ?? 0m;
							if (((sameUom ? artran.Qty : artran.BaseQty) ?? 0m) != 0m && (artran.SOShipmentLineNbr == null || artran.TaskID != null))
							{
								object tranAmt = newline.TranAmt * (sameUom ? newline.Qty / artran.Qty : newline.BaseQty / artran.BaseQty);
								docgraph.LSSelectDataMember.Cache.RaiseFieldUpdating<INTran.tranAmt>(newline, ref tranAmt);
								newline.TranAmt = (decimal?)tranAmt;
							}

							docgraph.LSSelectDataMember.Cache.RaiseRowUpdated(newline, copy);
						}
					}
				}

				if (docgraph.LSSelectDataMember.Cache.IsDirty)
				{
					using (PXTransactionScope ts = new PXTransactionScope())
					{
						docgraph.Save.Press();

						bool shipmentReleased = ShouldReleaseShipmentOnPost(args, reattachedPlans);
						Base.Document.Current.Released = shipmentReleased;

						UpdateStatusOnPostShipment(Base.Document.Current);
						Base.Document.Cache.MarkUpdated(Base.Document.Current, assertError: true);

						Base.Save.Press();

						INRegister existing;
						if ((existing = list.Find(docgraph.INRegisterDataMember.Current)) == null)
						{
							list.Add(docgraph.INRegisterDataMember.Current);
						}
						else
						{
							docgraph.INRegisterDataMember.Cache.RestoreCopy(existing, docgraph.INRegisterDataMember.Current);
						}
						ts.Complete();
					}
				}
				else
				{
					SOShipment shipment = Base.Document.Current;

					bool isTransfer = shipment.BilledOrderCntr == 0 &&
						shipment.UnbilledOrderCntr == 0 &&
						shipment.ReleasedOrderCntr == 0;

					if (isTransfer)
					{
						bool shouldReleaseTransferOnPost = ShouldReleaseTransferOnPost(args, shipment);

						if (shouldReleaseTransferOnPost)
						{
							shipment.Released = true;
							UpdateStatusOnPostShipment(shipment);
							Base.Document.Cache.MarkUpdated(shipment);
							Base.Save.Press();
						}
					}
				}
			}
			finally
			{
				docgraph.RowPersisted.RemoveHandler<INTran>(ShipmentINTranRowPersisted);
			}
		}

		public virtual void ShipmentINTranRowPersisted(PXCache sender, PXRowPersistedEventArgs e)
		{
			INTran row = e.Row as INTran;

			if (e.Operation != PXDBOperation.Insert || e.TranStatus != PXTranStatus.Open || row == null)
			{
				return;
			}

			using (PXDataRecord rec = PXDatabase.SelectSingle<INTran>(
				new PXDataField<INTran.refNbr>(),
				new PXDataFieldValue<INTran.sOShipmentType>(row.SOShipmentType),
				new PXDataFieldValue<INTran.sOShipmentNbr>(row.SOShipmentNbr),
				new PXDataFieldValue<INTran.sOShipmentLineNbr>(row.SOShipmentLineNbr),
				new PXDataFieldValue<INTran.docType>(row.DocType),
				new PXDataFieldValue<INTran.refNbr>(row.RefNbr, PXComp.NE)))
			{
				if (rec != null)
				{
					throw new PXException(ErrorMessages.RecordAddedByAnotherProcess, sender.DisplayName, ErrorMessages.ChangesWillBeLost);
				}
			}
		}

		/// <summary>Returns command and parameters for it that returns <see cref="PXResultset{T0, T1, T2}"/> of SOShipLine, SOShipLineSplit, INItemPlan for arguments provided.</summary>
		protected virtual (BqlCommand, object[]) GetShipLinesForDemandCommandAndParameters(PostShipmentArgs args)
		{
			return new(BqlCommand.CreateInstance(typeof(
				Select2<SOShipLine,
					InnerJoin<SOShipLineSplit,
						On<SOShipLineSplit.shipmentNbr, Equal<SOShipLine.shipmentNbr>,
							And<SOShipLineSplit.lineNbr, Equal<SOShipLine.lineNbr>>>,
					InnerJoin<INItemPlan, On<INItemPlan.supplyPlanID, Equal<SOShipLineSplit.planID>>>>,
				Where<SOShipLine.shipmentType.IsEqual<P.AsString.ASCII>.
					And<SOShipLine.shipmentNbr.IsEqual<P.AsString>>>>)),
				new[] { args.ShipmentType, args.ShipmentNbr });
		}

		protected virtual (BqlCommand, object[]) GetShipLinesToPostShipmentCommandAndParameters(PostShipmentArgs args)
		{
			return new(BqlCommand.CreateInstance(typeof(
				Select2<SOShipLine,
				InnerJoin<SOShipLineSplit,
					On<SOShipLineSplit.shipmentNbr, Equal<SOShipLine.shipmentNbr>,
					And<SOShipLineSplit.lineNbr, Equal<SOShipLine.lineNbr>>>,
				LeftJoin<ARTran,
					On<ARTran.sOShipmentNbr, Equal<SOShipLine.shipmentNbr>,
					And<ARTran.sOShipmentType, NotEqual<SOShipmentType.dropShip>,
					And<ARTran.lineType, Equal<SOShipLine.lineType>,
					// TODO: AC-336808
					And<ARTran.sOOrderType, Equal<SOShipLine.origOrderType>,
					And<ARTran.sOOrderNbr, Equal<SOShipLine.origOrderNbr>,
					And<ARTran.sOOrderLineNbr, Equal<SOShipLine.origLineNbr>,
					And<ARTran.sOShipmentLineGroupNbr, Equal<SOShipLine.invoiceGroupNbr>,
					And<ARTran.canceled, Equal<False>,
					And<ARTran.isCancellation, Equal<False>>>>>>>>>>,
				LeftJoin<INTran,
					On<INTran.sOShipmentNbr, Equal<SOShipLine.shipmentNbr>,
					And<INTran.sOShipmentType, NotEqual<SOShipmentType.dropShip>,
					And<INTran.sOShipmentLineNbr, Equal<SOShipLine.lineNbr>>>>,
				LeftJoin<INItemPlan, On<INItemPlan.planID, Equal<SOShipLineSplit.planID>>>>>>,
				Where<SOShipLine.shipmentType.IsEqual<@P.AsString.ASCII>.
					And<SOShipLine.shipmentNbr.IsEqual<@P.AsString>>.
					And<INTran.refNbr.IsNull>>,
				OrderBy<Asc<SOShipLine.shipmentNbr, Asc<SOShipLine.lineNbr>>>>)),
				new[] { args.ShipmentType, args.ShipmentNbr });
		}

		protected virtual void SetINTranFromShipLine(INTran newline, PostShipmentArgs args, GL.Branch branch, PXResult<SOShipLine> pxResult)
		{
			SOShipLine line = pxResult;
			SOShipLineSplit split = PXResult.Unwrap<SOShipLineSplit>(pxResult);
			ARTran artran = PXResult.Unwrap<ARTran>(pxResult);

			newline.TranType = line.TranType;
			newline.SOShipmentNbr = line.ShipmentNbr;
			newline.SOShipmentType = line.ShipmentType;
			newline.SOShipmentLineNbr = line.LineNbr;
			newline.SOOrderType = line.OrigOrderType;
			newline.SOOrderNbr = line.OrigOrderNbr;
			newline.SOOrderLineNbr = line.OrigLineNbr;
			newline.SOLineType = line.LineType;
			newline.ARDocType = artran.TranType;
			newline.ARRefNbr = artran.RefNbr;
			newline.ARLineNbr = artran.LineNbr;
			newline.BAccountID = line.CustomerID;

			newline.BranchID = args.ShipmentType == SOShipmentType.Transfer ? branch.BranchID : artran.BranchID;
			newline.UpdateShippedNotInvoiced = false;

			newline.IsSpecialOrder = line.IsSpecialOrder;

			newline.ProjectID = line.ProjectID;
			newline.TaskID = line.TaskID;
			newline.CostCodeID = line.CostCodeID;

			newline.IsStockItem = split.IsStockItem;
			newline.InventoryID = split.InventoryID;
			newline.SiteID = line.SiteID;
			newline.ToSiteID = Base.Document.Current.DestinationSiteID;
			newline.InvtMult = line.InvtMult;
			newline.IsIntercompany = line.IsIntercompany;
			newline.Qty = 0m;

			if (line.InventoryID != split.InventoryID)
			{
				newline.IsComponentItem = split.IsComponentItem;
				newline.SubItemID = split.SubItemID;
				newline.UOM = split.UOM;
				newline.UnitPrice = 0m;
				newline.UnitCost = 0;
				newline.TranDesc = null;
			}
			else
			{
				newline.SubItemID = line.SubItemID;
				newline.UOM = line.UOM;
				newline.UnitPrice = INUnitAttribute.ConvertFromTo<INTran.inventoryID>(args.INRegisterEntry.LSSelectDataMember.Cache,
					newline, newline.UOM, artran.UOM, artran.UnitPrice ?? 0m, INPrecision.UNITCOST);
				newline.UnitCost = line.UnitCost;
				newline.TranDesc = line.TranDesc;
				newline.ReasonCode = line.ReasonCode;

				newline.OrigUOM = line.UOM;
				newline.OrigFullQty = line.ShippedQty;
				newline.BaseOrigFullQty = line.BaseShippedQty;
			}
		}

		protected virtual void SplitDemandAndAssignSupply(PostShipmentArgs args, SOShipLine line, SOShipLineSplit splitcopy, INTranSplit newsplit, List<INItemPlan> demandPlans)
		{
			decimal? restShipQty = line.BaseShippedQty;
			foreach (INItemPlan demandPlan in demandPlans)
			{
				if (restShipQty >= demandPlan.PlanQty)
				{
					demandPlan.SupplyPlanID = newsplit.PlanID;
					args.INRegisterEntry.Caches<INItemPlan>().MarkUpdated(demandPlan, assertError: true);
					restShipQty -= demandPlan.PlanQty;
				}
				else
				{
					restShipQty -= SplitDemandAndAssignSupply(args, line, demandPlan, newsplit, restShipQty);
				}
			}
		}

		protected virtual void UpdateStatusOnPostShipment(SOShipment shipment)
		{
			if (shipment.UnbilledOrderCntr == 0 &&
				shipment.BilledOrderCntr == 0 &&
				shipment.ReleasedOrderCntr == 0 &&
				shipment.Released == true)
			{
				shipment.Status = SOShipmentStatus.Completed;
			}
		}

		protected virtual IEnumerable<PostShipmentArgs> GetPostShipmentArgs(SOShipment shiporder, INRegisterEntryBase docgraph, DocumentList<INRegister> list)
		{
			return Enumerable.Empty<PostShipmentArgs>();
		}

		protected virtual bool ShouldReleaseShipmentOnPost(PostShipmentArgs args, List<INItemPlan> reattachedPlans)
		{
			return true;
		}

		protected virtual bool ShouldReleaseTransferOnPost(PostShipmentArgs args, SOShipment shipment)
		{
			return false;
		}

		protected virtual decimal? SplitDemandAndAssignSupply(PostShipmentArgs args, SOShipLine line, INItemPlan demandPlan, INTranSplit newsplit, decimal? restShipQty)
		{
			return 0m;
		}

		[PXInternalUseOnly]
		protected virtual void SetSuppressWorkflowOnUpdateIN()
			=> PXTransactionScope.SetSuppressWorkflow(true);
	}
}
