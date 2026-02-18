#nullable enable
using PX.Data;
using PX.Data.BQL.Fluent;
using System;
using PX.Objects.IN;
using PX.Objects.AM.Attributes;
using System.Linq;
using PX.Objects.CS;
using PX.Objects.GL;
using System.Collections.Generic;
using System.Text;
using PX.Data.BQL;

namespace PX.Objects.AM
{
	public abstract class AMReleaseProcessBase<TGraph> : PXGraph<TGraph>
		where TGraph : PXGraph, new()
	{
		public SelectFrom<AMBatch>.View BatchRecs = null!;
		public SelectFrom<AMMTran>.View TranRecs = null!;
		public SelectFrom<AMMTranSplit>.View SplitRecs = null!;
		public SelectFrom<AMProdEvnt>.View ProductionEvents = null!;

		public PXSetup<AMPSetup> ProductionSetup = null!;
		public PXSetup<INSetup> InventorySetup = null!;

		[PXHidden]
		public SelectFrom<AMClockTran>.View ClockTranRecs = null!;
		[PXHidden]
		public SelectFrom<AMToolMst>.View ToolMaster = null!;
		[PXHidden]
		public SelectFrom<AMToolMstCurySettings>.View ToolMasterCury = null!;
		[PXHidden]
		public SelectFrom<AMProdMatlLotSerial>.View MatlLotSerialRecs = null!;

		public abstract void ReleaseDocProc(AMBatch doc);

		internal bool IsNewReleaseProcess;

		#region Cache Attached

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		protected virtual void _(Events.CacheAttached<AMMTran.reasonCodeID> e) { }

		[OperationIDField]
		protected virtual void _(Events.CacheAttached<AMMTran.operationID> e) { }

		[PXDefault(typeof(AMPSetup.defaultOrderType), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<AMMTran.orderType> e) { }

		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		protected virtual void _(Events.CacheAttached<AMMTran.prodOrdID> e) { }

		[Inventory]
		protected virtual void _(Events.CacheAttached<AMMTran.inventoryID> e) { }

		[SiteAvail(typeof(AMMTran.inventoryID), typeof(AMMTran.subItemID), typeof(AMMTran.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMMTran.siteID> e) { }

		[PXRestrictor(typeof(Where<INLocation.active, Equal<True>>), PX.Objects.IN.Messages.InactiveLocation, typeof(INLocation.locationCD), CacheGlobal = true)]
		[Location(typeof(AMMTran.siteID))]
		protected virtual void _(Events.CacheAttached<AMMTran.locationID> e) { }

		[PXRestrictor(typeof(Where<INLocation.active, Equal<True>>), PX.Objects.IN.Messages.InactiveLocation, typeof(INLocation.locationCD), CacheGlobal = true)]
		[Location(typeof(AMMTranSplit.siteID))]
		protected virtual void _(Events.CacheAttached<AMMTranSplit.locationID> e) { }

		[INUnit(typeof(AMMTran.inventoryID))]
		protected virtual void _(Events.CacheAttached<AMMTran.uOM> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXRemoveBaseAttribute(typeof(PXFormulaAttribute))]
		protected virtual void _(Events.CacheAttached<AMMTran.wIPAcctID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXRemoveBaseAttribute(typeof(PXFormulaAttribute))]
		protected virtual void _(Events.CacheAttached<AMMTran.wIPSubID> e) { }

		[PXDBGuid]
		protected virtual void _(Events.CacheAttached<AMMTran.noteID> e) { /* Prevent joined lookup to note table */ }

		[PXDBGuid]
		protected virtual void _(Events.CacheAttached<AMProdItem.noteID> e) { /* Prevent joined lookup to note table */ }

		[PXDBGuid]
		protected virtual void _(Events.CacheAttached<AMProdOper.noteID> e) { /* Prevent joined lookup to note table */ }

		[WorkCenterIDField]
		protected virtual void _(Events.CacheAttached<AMProdOper.wcID> e) { }

		[RevisionIDField(DisplayName = "BOM Revision")]
		protected virtual void _(Events.CacheAttached<AMProdItem.bOMRevisionID> e) { }

		[AMOrderTypeField(DisplayName = "Source Order Type")]
		protected virtual void _(Events.CacheAttached<AMProdItem.sourceOrderType> e) { }

		[ProductionNbr(DisplayName = "Source Production Nbr")]
		protected virtual void _(Events.CacheAttached<AMProdItem.sourceProductionNbr> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.setupTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.runUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.machineUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.queueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.finishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.moveTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.planMachineTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMProdOper.actualMachineTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.setupTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.runUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.machineUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.queueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.finishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.moveTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultQueueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultFinishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMWC.defaultMoveTime> e) { }

		#endregion

		#region Document Checks

		protected virtual void RunAllDocGeneralChecks(AMBatch doc, PXResultset<AMMTran> results)
		{
			foreach (AMMTran tran in TransByProdOrder(results))
			{
				RaiseProdOrdIDVerifying(TranRecs.View.Cache, tran);
			}
		}

		protected virtual List<AMMTran> TransByProdOrder(PXResultset<AMMTran> results)
			=> results.ToFirstTableList().GroupBy(g => new { g.OrderType, g.ProdOrdID })
				.Select(s => s.First()).ToList();

		protected virtual void RaiseProdOrdIDVerifying(PXCache cache, AMMTran tran)
		{
			if (string.IsNullOrWhiteSpace(tran.ProdOrdID)) { return; }
			object prodOrderID = tran.ProdOrdID;
			cache.RaiseFieldVerifying<AMMTran.prodOrdID>(tran, ref prodOrderID);
		}

		protected virtual void RunMoveTransactionChecks(AMBatch doc, MoveOperationQtyBuilder builder)
		{
			if (builder == null)
			{
				return;
			}

#if DEBUG
			var sw = System.Diagnostics.Stopwatch.StartNew();
#endif
			CheckTranAttributes(doc);
#if DEBUG
			var lastElapsed = sw.Elapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(lastElapsed, "CheckTranAttributes"));
#endif
			CheckScrapReturn(builder);
#if DEBUG
			lastElapsed = sw.Elapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(lastElapsed, "CheckScrapReturn"));
#endif
			CheckMoveOnCompletedOrder(builder.AllTranRows);
#if DEBUG
			lastElapsed = sw.Elapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(lastElapsed, "CheckMoveOnCompletedOrder"));
#endif
			CheckControlPointQty(builder);
#if DEBUG
			lastElapsed = sw.Elapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(lastElapsed, "CheckControlPointQty"));
#endif
			CheckNegMoveQty(doc, builder.AllTranRowsAMMTran);
#if DEBUG
			var currentElapsed = sw.Elapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(currentElapsed - lastElapsed, "CheckNegMoveQty"));
			lastElapsed = currentElapsed;
#endif
			CheckOverCompletedOrders(builder);
#if DEBUG
			currentElapsed = sw.Elapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(currentElapsed - lastElapsed, "CheckOverCompletedOrders"));
			lastElapsed = currentElapsed;
#endif
			CheckUnderIssuedMaterial(builder);
#if DEBUG
			currentElapsed = sw.Elapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(currentElapsed - lastElapsed, "CheckInterBranchTransaction"));
			lastElapsed = currentElapsed;
#endif
			CheckInterBranchTransaction(doc, builder);
#if DEBUG
			sw.Stop();
			currentElapsed = sw.Elapsed;
			lastElapsed = currentElapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(currentElapsed - lastElapsed, "CheckUnderIssuedMaterial"));
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(sw.Elapsed, "Total"));
#endif
			CheckDuplicateSerialNumber(doc);
#if DEBUG
			sw.Stop();
			currentElapsed = sw.Elapsed;
			lastElapsed = currentElapsed;
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(currentElapsed - lastElapsed, "CheckDuplicateSerialNumber"));
			AMDebug.TraceWriteMethodName(PXTraceHelper.CreateTimespanMessage(sw.Elapsed, "Total"));
#endif
		}

		/// <summary>
		/// Validate over return scraps for a particular operation
		/// </summary>
		/// <param name="builder"></param>
		/// <exception cref="PXException"></exception>
		protected virtual void CheckScrapReturn(MoveOperationQtyBuilder builder)
		{
			var groupedTransactions = builder.AllTranRowsAMMTran.GroupBy(g => new { g.OrderType, g.ProdOrdID, g.OperationID });
			foreach (var item in groupedTransactions)
			{
				var operation = builder.AllTranRows
					.Select(s => s.GetItem<AMProdOper>())
					.First(a => a.OrderType == item.Key.OrderType
							&& a.ProdOrdID == item.Key.ProdOrdID
							&& a.OperationID == item.Key.OperationID);
				decimal? scrapSum = item.Sum(s => s.QtyScrapped);
				if (scrapSum < 0 && Math.Abs(scrapSum.Value) > operation.QtyScrapped)
				{
					throw new PXException(Messages.NegativeScrapReversalValidationError,
						UomHelper.FormatQty(Math.Abs(scrapSum.Value)),
						operation.OrderType,
						operation.ProdOrdID,
						operation.OperationCD,
						UomHelper.FormatQty(operation.QtyScrapped));
				}
			}
		}

		/// <summary>
		/// Check all transaction attributes on a move/labor document
		/// </summary>
		/// <param name="doc">Move/Labor document to validate the attributes</param>
		protected virtual void CheckTranAttributes(AMBatch doc)
		{
			if (doc == null || doc.DocType == null)
			{
				throw new PXArgumentException("doc");
			}

			if (doc.DocType != AMDocType.Labor
				&& doc.DocType != AMDocType.Move)
			{
				return;
			}

			var sb = new System.Text.StringBuilder();

			foreach (PXResult<AMMTranAttribute, AMMTran> result in PXSelectJoin<AMMTranAttribute,
				InnerJoin<AMMTran, On<AMMTranAttribute.docType, Equal<AMMTran.docType>,
					And<AMMTranAttribute.batNbr, Equal<AMMTran.batNbr>,
					And<AMMTranAttribute.tranLineNbr, Equal<AMMTran.lineNbr>>>>>,
				Where<AMMTranAttribute.docType, Equal<Required<AMMTranAttribute.docType>>,
					And<AMMTranAttribute.batNbr, Equal<Required<AMMTranAttribute.batNbr>>>>>.Select(this, doc.DocType, doc.BatNbr))
			{
				var attribute = (AMMTranAttribute)result;
				var tran = (AMMTran)result;

				if (attribute == null || string.IsNullOrWhiteSpace(attribute.BatNbr)
					|| tran == null || string.IsNullOrWhiteSpace(tran.BatNbr)
					|| tran.Released == true)
				{
					continue;
				}

				if (!string.IsNullOrWhiteSpace(tran.ProdOrdID)
					&& (tran.Qty.GetValueOrDefault() != 0 || tran.QtyScrapped.GetValueOrDefault() != 0)
					&& attribute.TransactionRequired.GetValueOrDefault()
					&& string.IsNullOrWhiteSpace(attribute.Value))
				{
					sb.AppendLine(Messages.GetLocal(Messages.TranLineRequiresAttribute,
						AMDocType.GetDocTypeDesc(attribute.DocType),
						attribute.BatNbr.TrimIfNotNullEmpty(),
						attribute.TranLineNbr,
						attribute.Label.TrimIfNotNullEmpty()));
				}
			}

			if (!string.IsNullOrWhiteSpace(sb.ToString()))
			{
				throw new PXException(sb.ToString());
			}
		}

		/// <remarks>Extended in <see cref="GraphExtensions.AMReleaseProcessBaseValidationExtension{TGraph}"/></remarks>
		protected virtual void CheckUnderIssuedMaterial(MoveOperationQtyBuilder builder) { }

		protected virtual Dictionary<string, bool> GetOrderTypeRequiresOverIssueVerify(PXResultset<AMMTran> allTrans)
		{
			var dictionary = new Dictionary<string, bool>();
			foreach (AMMTran s in allTrans.RowCast<AMMTran>()
							.GroupBy(g => new { g.OrderType })
							.Select(s => s.First()))
			{
				var key = s.OrderType;
				var orderType = AMOrderType.PK.Find(this, key);
				if (orderType != null)
				{
					dictionary[key] = orderType.OverIssueMaterial == SetupMessage.ErrorMsg;
				}
			}
			return dictionary;
		}

		protected virtual Dictionary<string, decimal> GetMaterialTotalQuantity(PXResultset<AMMTran> allTrans)
		{
			var dictionary = new Dictionary<string, decimal>();
			foreach (AMMTran ammTran in allTrans)
			{
				var qty = ammTran?.Qty ?? 0m;
				if (qty == 0m) { continue; }

				var key = MaterialTranKey(ammTran);
				if (dictionary.TryGetValue(key, out var totalQuantity))
				{
					qty += totalQuantity;
				}
				dictionary[key] = qty;
			}
			return dictionary;
		}

		protected virtual string MaterialTranKey(AMMTran? tran)
			=> tran?.OrderType == null ? string.Empty : string.Join(";", tran.OrderType.Trim(), tran.ProdOrdID.Trim(), tran.OperationID, tran.MatlLineId);

		[Obsolete("Use AM.GraphExtensions.AMReleaseProcessBaseValidationExtension{TGraph}.CheckOverIssuedMaterial(PXCache, AMMTran, decimal). This method will be removed in 2026R1")]
		protected virtual void CheckOverIssuedMaterial(AMMTran ammTran, PXResultset<AMMTran> allTrans)
		{
			throw new NotImplementedException();
		}

		/// <summary>
		/// Validate operation control point quantity
		/// </summary>
		protected virtual void CheckControlPointQty(MoveOperationQtyBuilder builder)
		{
			var errorMessages = new System.Text.StringBuilder();
			var orderHash = new HashSet<string>();
			foreach (PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper> result in builder.AllTranRows)
			{
				var tran = result.GetItem<AMMTran>();
				var prodOper = result.GetItem<AMProdOper>();
				if (prodOper == null
					|| !orderHash.Add(string.Join(":", prodOper.OrderType, prodOper.ProdOrdID, prodOper.OperationID))
					|| tran.Released == true)
				{
					continue;
				}

				var operTotals = builder.GetMoveOperationTotals(tran);

				if (!operTotals.HasControlPoints)
				{
					continue;
				}

				ProductionTransactionHelper.CheckControlPointQuantity(tran, operTotals, result.GetItem<AMProdItem>(), out var eMessage);

				if (!string.IsNullOrWhiteSpace(eMessage))
				{
					errorMessages.Append($"{eMessage} ");
				}
			}

			if (errorMessages.Length != 0)
			{
				throw new AMTransactionFailedCheckException(errorMessages.ToString());
			}
		}

		/// <summary>
		/// Check returning qty and make sure the numbers make sense  
		/// </summary>
		/// <param name="doc"></param>
		/// <param name="results"></param>
		protected virtual void CheckNegMoveQty(AMBatch doc, List<AMMTran> results)
		{
			if (results == null || doc.DocType != AMDocType.Labor && doc.DocType != AMDocType.Move)
			{
				return;
			}

			foreach (var result in results)
			{
				if (result.Released == true || result.Qty.GetValueOrDefault() >= 0)
				{
					continue;
				}
				if (ProductionTransactionHelper.TryCheckNegativeMoveQty(TranRecs.Cache, result, result.Qty.GetValueOrDefault(), results, out var rowException))
				{
					throw rowException;
				}
			}
		}

		/// <summary>
		/// Check all transactions for attempted transactions move on a completed order.
		/// </summary>
		/// <remarks>Extended in <see cref="AM.GraphExtensions.AMReleaseProcessBaseValidationExtension{TGraph}"/></remarks>
		protected virtual void CheckMoveOnCompletedOrder(List<PXResult<AMMTran, InventoryItem, AMOrderType, AMProdItem, AMProdOper>> results) {	}

		/// <summary>
		/// Check all transactions for over completion
		/// </summary>
		/// <param name="builder">Builder containing pre-processed operation quantity data</param>
		protected virtual void CheckOverCompletedOrders(MoveOperationQtyBuilder builder)
		{
			if (builder == null)
			{
				return;
			}

			foreach (var result in builder.AllTranRows)
			{
				var ammTran = (AMMTran)result;
				var orderType = (AMOrderType)result;
				var prodItem = (AMProdItem)result;
				var prodOper = (AMProdOper)result;

				if (ammTran == null
					|| string.IsNullOrWhiteSpace(ammTran.ProdOrdID)
					|| string.IsNullOrWhiteSpace(ammTran.DocType)
					|| orderType?.OrderType == null
					|| prodItem?.ProdOrdID == null
					|| ammTran.Released == true)
				{
					continue;
				}

				if (ammTran.DocType != AMDocType.Labor
					&& ammTran.DocType != AMDocType.Move)
				{
					break;
				}


				var operTotal = builder.GetMoveOperationTotals(ammTran)?.GetOperationTotal(new AMProdOper { OrderType = ammTran.OrderType, ProdOrdID = ammTran.ProdOrdID, OperationID = ammTran.OperationID });
				if (operTotal == null) { continue; }

				var moveQty = operTotal.TransactionTotalMoveBaseQty - (ProductionSetup.Current.InclScrap.GetValueOrDefault() ? 0m : operTotal.TransactionTotalScrapBaseQty);
				CheckOverCompletedOrders(ammTran, prodOper, prodItem, orderType, moveQty);
			}
		}

		/// <remarks>Extended in <see cref="AM.GraphExtensions.AMReleaseProcessBaseValidationExtension{TGraph}"/></remarks>
		protected virtual void CheckOverCompletedOrders(AMMTran ammTran, AMProdOper prodOper, AMProdItem prodItem, AMOrderType orderType, decimal moveQty) { }

		/// <summary>
		/// Check all transactions for Repeat Serial Number in current Batch
		/// Equivalent to IN Error Duplicate Serial Number found in Document
		/// Also Check if the Serial Number has already been Issued
		/// </summary>
		protected virtual void CheckDuplicateSerialNumber(AMBatch doc)
		{
			if (doc == null || !PXAccess.FeatureInstalled<FeaturesSet.lotSerialTracking>())
			{
				return;
			}

			var itemLots = new HashSet<string>();
			var sb = new StringBuilder();

			var bySubItem = PXAccess.FeatureInstalled<FeaturesSet.subItem>();

			foreach (AMDuplicateSerialNumber duplicateResult in PXSelect<
				AMDuplicateSerialNumber,
				Where<AMDuplicateSerialNumber.docType, Equal<Required<AMDuplicateSerialNumber.docType>>,
					And<AMDuplicateSerialNumber.batNbr, Equal<Required<AMDuplicateSerialNumber.batNbr>>
				>>>.Select(this, doc.DocType, doc.BatNbr))
			{
				if (duplicateResult == null
					|| string.IsNullOrWhiteSpace(duplicateResult.LotSerialNbr)
					|| string.IsNullOrWhiteSpace(duplicateResult.ProdOrdID)
					|| string.IsNullOrWhiteSpace(duplicateResult.OrderType)
					|| duplicateResult.InventoryID == null
					|| duplicateResult.TranQty.GetValueOrDefault() == 0
					|| duplicateResult.InvtMult.GetValueOrDefault() == 0
					|| duplicateResult.Released == true)
				{
					continue;
				}

				var si = bySubItem ? duplicateResult.SubItemID.GetValueOrDefault() : 0;
				var newValue = itemLots.Add(string.Join(":", duplicateResult.InventoryID, duplicateResult.LotSerialNbr, si));

				// Check for Duplicate in Document
				if (!newValue)
				{
					sb.AppendLine(Messages.GetLocal(
					Messages.DuplicateSerialNumberInDocument,
					duplicateResult.InventoryCD.TrimIfNotNullEmpty(),
					duplicateResult.LotSerialNbr.TrimIfNotNullEmpty(),
					duplicateResult.OrderType.TrimIfNotNullEmpty(),
					duplicateResult.ProdOrdID.TrimIfNotNullEmpty()));
					continue;
				}

				var isLastOperMove =
					(duplicateResult.DocType == AMDocType.Move || duplicateResult.DocType == AMDocType.Labor) &&
					duplicateResult.LastOper.GetValueOrDefault();

				var isReceipt = (isLastOperMove || duplicateResult.DocType == AMDocType.Material) &&
								duplicateResult.InvtMult > 0;

				if (isReceipt)
				{
					if (duplicateResult.QtyOnHand.GetValueOrDefault() > 0)
					{
						sb.AppendLine(Messages.GetLocal(
							PX.Objects.IN.Messages.SerialNumberAlreadyReceived,
							duplicateResult.InventoryCD.TrimIfNotNullEmpty(),
							duplicateResult.LotSerialNbr.TrimIfNotNullEmpty()));
					}
					continue;
				}

				var isIssue = (isLastOperMove || duplicateResult.DocType == AMDocType.Material) &&
							  duplicateResult.InvtMult < 0;

				// If when used the INLotSerialStatus record should be null so QtyOnHand would be null if not yet issued, otherwise would contain a value(record)
				if (isIssue && (duplicateResult.LotSerAssign == INLotSerAssign.WhenReceived && duplicateResult.QtyOnHand.GetValueOrDefault() <= 0 ||
								duplicateResult.LotSerAssign == INLotSerAssign.WhenUsed && duplicateResult.QtyOnHand.GetValueOrDefault() > 0))
				{
					sb.AppendLine(Messages.GetLocal(
						Messages.DuplicateSerialNumber,
						duplicateResult.InventoryCD.TrimIfNotNullEmpty(),
						duplicateResult.LotSerialNbr.TrimIfNotNullEmpty(),
						duplicateResult.OrderType.TrimIfNotNullEmpty(),
						duplicateResult.ProdOrdID.TrimIfNotNullEmpty()));
				}
			}

			if (sb.Length == 0)
			{
				return;
			}

			throw new AMTransactionFailedCheckException(sb.ToString());
		}

		/// <summary>
		/// Check all transactions, if the branch ID doesn't match
		/// make sure an account mapping is set up between the branches
		/// </summary>
		protected virtual void CheckInterBranchTransaction(AMBatch doc, MoveOperationQtyBuilder builder)
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.interBranch>())
				return;

			foreach (var result in builder.AllTranRows)
			{
				var tran = (AMMTran)result;
				var item = (InventoryItem)result;
				//the GLtran for the receipt will use site.branchid so we have to check it against the batch branch ahead of time
				var tranSite = INSite.PK.Find(this, tran.SiteID);
				if (!GetAccountMapping(this, doc, item, tranSite, out var mapfrom, out var mapto))
				{
					Branch branchfrom = (Branch)PXSelectorAttribute.Select<AMBatch.branchID>(BatchRecs.Cache, doc, doc.BranchID);
					Branch branchto = (Branch)PXSelectorAttribute.Select<INSite.branchID>(this.Caches[typeof(INSite)], tranSite, tranSite.BranchID);

					throw new PXException(GL.Messages.BrachAcctMapMissing, (branchfrom != null ? branchfrom.BranchCD : "Undefined"), (branchto != null ? branchto.BranchCD : "Undefined"));
				}
			}
		}

		/// <summary>
		/// Check that there is an account mapping between branches
		/// </summary>
		public static bool GetAccountMapping(PXGraph graph, AMBatch batch, InventoryItem item, INSite tranSite, out BranchAcctMapFrom? mapfrom, out BranchAcctMapTo? mapto)
		{
			mapfrom = null;
			mapto = null;

			if (batch.BranchID == tranSite.BranchID || tranSite.BranchID == null || item.InvtAcctID == null) return true;

			Branch branch = (Branch)PXSelectorAttribute.Select<INSite.branchID>(graph.Caches[typeof(INSite)], tranSite, tranSite.BranchID);

			if (branch == null)
			{
				throw new PXException(GL.Messages.BranchMissing);
			}

			Branch batchBranch = (Branch)PXSelectorAttribute.Select<AMBatch.branchID>(graph.Caches[typeof(AMBatch)], batch, batch.BranchID);
			GL.DAC.Organization batchOrganization = OrganizationMaint.FindOrganizationByID(graph, batchBranch.OrganizationID);


			if (!(batchBranch.OrganizationID != branch.OrganizationID
				|| batchOrganization.OrganizationType == GL.DAC.OrganizationTypes.WithBranchesBalancing
				&& tranSite.BranchID != batch.BranchID))
			{
				return true;
			}

			if (!PXAccess.FeatureInstalled<FeaturesSet.interBranch>()) return false;

			Account account = (Account)PXSelectorAttribute.Select<InventoryItem.invtAcctID>(graph.Caches[typeof(InventoryItem)], item, item.InvtAcctID);

			if (account == null)
			{
				throw new PXException(GL.Messages.AccountMissing);
			}

			mapfrom = PXSelectReadonly<BranchAcctMapFrom, Where<BranchAcctMapFrom.fromBranchID, Equal<Required<Batch.branchID>>,
				And<BranchAcctMapFrom.toBranchID, Equal<Required<GLTran.branchID>>, And<Required<Account.accountCD>,
				Between<BranchAcctMapFrom.fromAccountCD, BranchAcctMapFrom.toAccountCD>>>>>.Select(graph, batch.BranchID, tranSite.BranchID, account.AccountCD);
			if (mapfrom == null)
			{
				mapfrom = PXSelectReadonly<BranchAcctMapFrom, Where<BranchAcctMapFrom.fromBranchID, Equal<Required<Batch.branchID>>,
					And<BranchAcctMapFrom.toBranchID, IsNull, And<Required<Account.accountCD>,
					Between<BranchAcctMapFrom.fromAccountCD, BranchAcctMapFrom.toAccountCD>>>>>.Select(graph, batch.BranchID, account.AccountCD);

				if (mapfrom == null || mapfrom.MapSubID == null)
				{
					return false;
				}
			}

			mapto = PXSelectReadonly<BranchAcctMapTo, Where<BranchAcctMapTo.toBranchID, Equal<Required<Batch.branchID>>,
				And<BranchAcctMapTo.fromBranchID, Equal<Required<GLTran.branchID>>, And<Required<Account.accountCD>,
				Between<BranchAcctMapTo.fromAccountCD, BranchAcctMapTo.toAccountCD>>>>>.Select(graph, batch.BranchID, tranSite.BranchID, account.AccountCD);
			if (mapto == null)
			{
				mapto = PXSelectReadonly<BranchAcctMapTo, Where<BranchAcctMapTo.toBranchID, Equal<Required<Batch.branchID>>, And<BranchAcctMapTo.fromBranchID, IsNull, And<Required<Account.accountCD>, Between<BranchAcctMapTo.fromAccountCD, BranchAcctMapTo.toAccountCD>>>>>.Select(graph, batch.BranchID, account.AccountCD);

				if (mapto == null || mapto.MapSubID == null)
				{
					return false;
				}
			}
			return true;
		}

		#endregion

		protected virtual void EnsureDocNote(AMBatch doc)
		{
			//This call will get down to EnsureNoteID which will auto create the record for us if it doesn't exist. We don't need note records for all transactions so no need to use AutoNoteIDAttribute.
			PXNoteAttribute.GetNoteID<AMBatch.noteID>(BatchRecs.Cache, doc);
		}

		protected virtual void CheckPreassignedSerialNumbers(AMBatch doc)
		{
			foreach (PXResult<AMMTranSplit, AMMTran, AMProdItem> result in PXSelectJoin<AMMTranSplit,
				InnerJoin<AMMTran, On<AMMTranSplit.docType, Equal<AMMTran.docType>,
					And<AMMTranSplit.batNbr, Equal<AMMTran.batNbr>,
					And<AMMTranSplit.lineNbr, Equal<AMMTran.lineNbr>>>>,
					InnerJoin<AMProdItem, On<AMMTran.orderType, Equal<AMProdItem.orderType>,
						And<AMMTran.prodOrdID, Equal<AMProdItem.prodOrdID>>>>>,
				Where<AMMTranSplit.docType, Equal<Required<AMMTranSplit.docType>>,
					And<AMMTranSplit.batNbr, Equal<Required<AMMTranSplit.batNbr>>>>>.Select(this, doc.DocType, doc.BatNbr))
			{
				var split = (AMMTranSplit)result;
				var tran = (AMMTran)result;
				var item = (AMProdItem)result;

				if (item.PreassignLotSerial == true && item.ParentLotSerialRequired == ParentLotSerialAssignment.OnIssue)
				{
					INLotSerClass lotClass = SelectFrom<INLotSerClass>
						.InnerJoin<InventoryItem>
							.On<INLotSerClass.lotSerClassID.IsEqual<InventoryItem.lotSerClassID>>
						.Where<InventoryItem.inventoryID.IsEqual<@P.AsInt>>.View.Select(this, tran.InventoryID);
					if (lotClass.LotSerTrack != INLotSerTrack.NotNumbered && string.IsNullOrEmpty(split.ParentLotSerialNbr))
					{
						throw new PXException(Messages.MaterialLotSerialNotAssigned, item.OrderType, item.ProdOrdID);
					}
				}
			}
		}

		/// <summary>
		/// Does the given transaction require a scrap WIP Adjustment transaction
		/// </summary>
		public virtual bool RequiresScrapTransaction(AMMTran row)
		{
			return row != null && (row.DocType == AMDocType.Labor ||
								   row.DocType == AMDocType.Move ||
								   row.DocType == AMDocType.Disassembly) &&
				   (row.QtyScrapped.GetValueOrDefault() != 0 && row.ScrapAction == ScrapAction.WriteOff ||
					row.Qty.GetValueOrDefault() != 0 && row.ScrapAction == ScrapAction.Quarantine &&
					row.IsScrap.GetValueOrDefault());
		}
	}
}
