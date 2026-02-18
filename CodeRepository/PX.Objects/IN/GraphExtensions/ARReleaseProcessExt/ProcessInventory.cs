using System;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.SO;
using PX.Objects.IN.InventoryRelease;
using GLTranInsertionContext = PX.Objects.AR.ARReleaseProcess.GLTranInsertionContext;
using PX.Objects.PM;
using PX.Objects.IN.Services;
using System.Collections.Generic;

namespace PX.Objects.IN.GraphExtensions.ARReleaseProcessExt
{
	public class ProcessInventory : PXGraphExtension<ARReleaseProcess>
	{
		public PXSetup<SOSetup> SOSetup;

		public PXSelectJoin<INTran,
				InnerJoin<SOShipLine, On<INTran.FK.SOShipmentLine>>,
				Where<SOShipLine.shipmentType, Equal<Current<ARTran.sOShipmentType>>,
					And<SOShipLine.shipmentNbr, Equal<Current<ARTran.sOShipmentNbr>>,
					And<SOShipLine.invoiceGroupNbr, Equal<Current<ARTran.sOShipmentLineGroupNbr>>,
					And<SOShipLine.origOrderType, Equal<Current<ARTran.sOOrderType>>,
					And<SOShipLine.origOrderNbr, Equal<Current<ARTran.sOOrderNbr>>,
					And<SOShipLine.origLineNbr, Equal<Current<ARTran.sOOrderLineNbr>>>>>>>>>
			intranselect;

		public override void Initialize()
		{
			base.Initialize();

			PXDBDefaultAttribute.SetDefaultForUpdate<INTran.refNbr>(intranselect.Cache, null, false);
			PXDBDefaultAttribute.SetDefaultForUpdate<INTran.tranDate>(intranselect.Cache, null, false);
			PXDBDefaultAttribute.SetDefaultForUpdate<INTran.origModule>(intranselect.Cache, null, false);
		}

		/// Overrides <seealso cref="ARReleaseProcess.ReleaseInvoiceTransactionPostProcessed(JournalEntry, ARInvoice, ARTran)"/>
		[PXOverride]
		public void ReleaseInvoiceTransactionPostProcessed(JournalEntry je, ARInvoice ardoc, ARTran n,
			Action<JournalEntry, ARInvoice, ARTran> base_ReleaseInvoiceTransactionPostProcessed)
		{
			base_ReleaseInvoiceTransactionPostProcessed(je, ardoc, n);

			ProcessARTranInventory(n, ardoc, je);
		}

		public virtual void ProcessARTranInventory(ARTran n, ARInvoice ardoc, JournalEntry je)
		{
			if (Base.IsIntegrityCheck) return;

			bool tranCostSet = false;
			if (!string.Equals(n.SOShipmentNbr, Constants.NoShipmentNbr))
				tranCostSet = HandleARTranCost(n, ardoc, je);

			HandleARTranCostOrig(n, tranCostSet);
		}

		public virtual bool HandleARTranCost(ARTran n, ARInvoice ardoc, JournalEntry je)
		{
			if (n.LineType.IsNotIn(SOLineType.Inventory, SOLineType.NonInventory))
				return false;

			bool tranCostSet = false;
			n.TranCost = 0m;

			foreach (INTran intran in GetINTransBoundToARTran(n))
			{
				intran.ARDocType = n.TranType;
				intran.ARRefNbr = n.RefNbr;
				intran.ARLineNbr = n.LineNbr;
				if (intran.InventoryID == n.InventoryID)
				{
					intran.UnitPrice = INUnitAttribute.ConvertFromTo<INTran.inventoryID>(
						this.intranselect.Cache,
						intran, intran.UOM, n.UOM, n.UnitPrice ?? 0m, INPrecision.UNITCOST);
					bool sameUom = string.Equals(intran.UOM, n.UOM, StringComparison.OrdinalIgnoreCase);
					bool signMismatch = n.DrCr == DrCr.Credit && n.SOOrderLineOperation == SOOperation.Receipt
						|| n.DrCr == DrCr.Debit && n.SOOrderLineOperation == SOOperation.Issue;
					intran.TranAmt = signMismatch ? -n.TranAmt : n.TranAmt;

					if ((sameUom ? n.Qty : n.BaseQty) != 0m && (n.SOShipmentLineNbr == null || n.TaskID != null))
					{
						object tranAmt = intran.TranAmt * (sameUom ? intran.Qty / n.Qty : intran.BaseQty / n.BaseQty);
						this.intranselect.Cache.RaiseFieldUpdating<INTran.tranAmt>(intran, ref tranAmt);
						intran.TranAmt = (decimal?)tranAmt;
					}
				}

				this.intranselect.Cache.MarkUpdated(intran, assertError: true);

				if (intran.Released == true)
				{
					var tranInvtMult = intran.InvtMult != 0 ? intran.InvtMult : INTranType.InvtMult(intran.TranType);
					bool reverseSign = tranInvtMult != INTranType.InvtMultFromInvoiceType(intran.ARDocType);

					INReleaseProcess.UpdateCustSalesStats(Base, intran);

					n.InvtReleased = true;

					var initem = InventoryItem.PK.Find(Base, n.InventoryID);
					if (initem != null && initem.StkItem != true && initem.KitItem == true && PXAccess.FeatureInstalled<FeaturesSet.kitAssemblies>() && this.SOSetup.Current != null)
					{
						switch (this.SOSetup.Current.SalesProfitabilityForNSKits)
						{
							case SalesProfitabilityNSKitMethod.NSKitStandardCostOnly: //do nothing 
								break;
							case SalesProfitabilityNSKitMethod.NSKitStandardAndStockComponentsCost: //kit standard cost will be added later
								n.TranCost += reverseSign? -intran.TranCost : intran.TranCost;
								n.TranCostOrig = n.TranCost;
								n.IsTranCostFinal = true;
								break;
							case SalesProfitabilityNSKitMethod.StockComponentsCostOnly:
								n.TranCost += reverseSign? -intran.TranCost : intran.TranCost;
								n.TranCostOrig = n.TranCost;
								n.IsTranCostFinal = true;
								tranCostSet = true;
								break;
						}
					}
					else
					{
						n.TranCost += reverseSign? -intran.TranCost : intran.TranCost;
						n.TranCostOrig = n.TranCost;
						n.IsTranCostFinal = true;
						tranCostSet = true;
					}
				}

				PostShippedNotInvoiced(intran, n, ardoc, je);
			}
			if (n.SOShipmentType == SO.SOShipmentType.DropShip)
			{
				foreach (INTran intran in PXSelect<INTran,
					Where<INTran.pOReceiptNbr, Equal<Current<ARTran.sOShipmentNbr>>,
						And<INTran.pOReceiptLineNbr, Equal<Current<ARTran.sOShipmentLineNbr>>,
						And<INTran.docType, Equal<IN.INDocType.adjustment>,
						And<INTran.released, Equal<True>, And<INTran.aRRefNbr, IsNull,
						And<INTran.sOShipmentNbr, IsNull>>>>>>>
					.SelectMultiBound(Base, new object[] { n }))
				{
					n.TranCost += intran.TranCost;
				}
			}

			return tranCostSet;
		}

		public virtual IEnumerable<INTran> GetINTransBoundToARTran(ARTran artran)
		{
			if (artran.SOShipmentType == SOShipmentType.DropShip)
			{
				return PXSelect<INTran,
					Where<INTran.sOShipmentType, Equal<Current<ARTran.sOShipmentType>>,
						And<INTran.sOShipmentNbr, Equal<Current<ARTran.sOShipmentNbr>>,
						And<INTran.sOOrderType, Equal<Current<ARTran.sOOrderType>>,
						And<INTran.sOOrderNbr, Equal<Current<ARTran.sOOrderNbr>>,
						And<INTran.sOOrderLineNbr, Equal<Current<ARTran.sOOrderLineNbr>>>>>>>>
					.SelectMultiBound(Base, new object[] { artran })
					.RowCast<INTran>();
			}
			else
			{
				return intranselect.View.SelectMultiBound(new object[] { artran }).RowCast<INTran>();
			}
		}

		public virtual void PostShippedNotInvoiced(INTran intran, ARTran n, ARInvoice ardoc, JournalEntry je)
		{
			if (intran.UpdateShippedNotInvoiced != true)
				return;
			if (intran.Released != true)
			{
				throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(AR.Messages.ShippedNotInvoicedINtranNotReleased, intran.RefNbr));
			}
			var trancosts = PXSelect<INTranCost,
				Where<INTranCost.costDocType, Equal<Required<INTranCost.costDocType>>,
					And<INTranCost.costRefNbr, Equal<Required<INTranCost.costRefNbr>>,
					And<INTranCost.lineNbr, Equal<Required<INTranCost.lineNbr>>>>>>
				.Select(Base, intran.DocType, intran.RefNbr, intran.LineNbr);

			PMProjectHelper.TryToGetProjectAndTask(Base, n?.ProjectID, n?.TaskID, out var project, out var task);

			foreach (INTranCost trancost in trancosts)
			{
				var itemPostClassRes = (PXResult<InventoryItem, INPostClass>)PXSelectJoin<InventoryItem,
					LeftJoin<INPostClass, On<INPostClass.postClassID, Equal<InventoryItem.postClassID>>>,
					Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>
					.Select(Base, intran.InventoryID);
				ReasonCode reasoncode = INTran.FK.ReasonCode.FindParent(Base, intran);
				INSite site = INSite.PK.Find(Base, intran.SiteID);

				if (trancost != null && trancost.COGSAcctID != null && intran != null)
				{
					bool isSalesTransaction = ((trancost.InvtMult == (short)1) ^ n.IsCancellation == true);
					PXCurrencyAttribute.CuryConvCury(Base.Caches[typeof(ARTran)], n, trancost.TranCost ?? 0m, out decimal curyTranCost);

					//Credit shipped-not-invoiced account
					GLTran tranFromIN = new GLTran();
					tranFromIN.SummPost = Base.SummPost;
					tranFromIN.BranchID = intran.BranchID;
					tranFromIN.TranType = n.TranType;
					tranFromIN.TranClass = GLTran.tranClass.ShippedNotInvoiced;

					tranFromIN.AccountID = intran.COGSAcctID ?? INReleaseProcess.GetAccountDefaults<INPostClass.cOGSAcctID>(Base, InventoryAccountServiceHelper.Params((InventoryItem)itemPostClassRes, site, (INPostClass)itemPostClassRes, intran, project, task));
					tranFromIN.SubID = intran.COGSSubID ?? INReleaseProcess.GetAccountDefaults<INPostClass.cOGSSubID>(Base, InventoryAccountServiceHelper.Params((InventoryItem)itemPostClassRes, site, (INPostClass)itemPostClassRes, intran, project, task));

					tranFromIN.CuryDebitAmt = isSalesTransaction ? curyTranCost : 0m;
					tranFromIN.DebitAmt = isSalesTransaction ? trancost.TranCost : 0m;
					tranFromIN.CuryCreditAmt = isSalesTransaction ? 0m : curyTranCost;
					tranFromIN.CreditAmt = isSalesTransaction ? 0m : trancost.TranCost;
					
					tranFromIN.RefNbr = n.RefNbr;
					tranFromIN.InventoryID = trancost.InventoryID;
					tranFromIN.Qty = isSalesTransaction ? trancost.Qty : -trancost.Qty;
					tranFromIN.UOM = intran.UOM;
					tranFromIN.TranDesc = intran.TranDesc;
					tranFromIN.TranDate = n.TranDate;
					bool isNonProject = trancost.InvtMult == (short)0;
					tranFromIN.ProjectID = isNonProject ? PM.ProjectDefaultAttribute.NonProject() : intran.ProjectID;
					tranFromIN.TaskID = isNonProject ? null : intran.TaskID;
					tranFromIN.CostCodeID = tranFromIN.CostCodeID;
					tranFromIN.Released = true;
					tranFromIN.TranLineNbr = (tranFromIN.SummPost == true) ? null : n.LineNbr;

					Base.InsertInvoiceDetailsINTranCostTransaction(je, tranFromIN,
						new GLTranInsertionContext { ARRegisterRecord = ardoc, ARTranRecord = n, INTranRecord = intran, INTranCostRecord = trancost });

					//Debit COGS account
					tranFromIN = new GLTran();
					tranFromIN.SummPost = Base.SummPost;
					tranFromIN.BranchID = n.BranchID;
					if (reasoncode?.Usage == ReasonCodeUsages.Issue)
					{
						tranFromIN.AccountID = reasoncode.AccountID;
						tranFromIN.SubID = INReleaseProcess.GetReasonCodeSubID(je, reasoncode, InventoryAccountServiceHelper.Params((InventoryItem)itemPostClassRes, site, (INPostClass)itemPostClassRes, project, task));
					}
					else
					{
						tranFromIN.AccountID = INReleaseProcess.GetAccountDefaults<INPostClass.cOGSAcctID>(Base, InventoryAccountServiceHelper.Params((InventoryItem)itemPostClassRes, site, (INPostClass)itemPostClassRes, project, task));
						if (((INPostClass)itemPostClassRes) != null && ((INPostClass)itemPostClassRes).COGSSubFromSales != true) //we cannot use intran here to retrive cogs/sales sub 
							tranFromIN.SubID = INReleaseProcess.GetAccountDefaults<INPostClass.cOGSSubID>(Base, InventoryAccountServiceHelper.Params((InventoryItem)itemPostClassRes, site, (INPostClass)itemPostClassRes, project, task));
						else
							tranFromIN.SubID = n.SubID;
					}

					tranFromIN.CuryDebitAmt = isSalesTransaction ? 0m : curyTranCost;
					tranFromIN.DebitAmt = isSalesTransaction ? 0m : trancost.TranCost;
					tranFromIN.CuryCreditAmt = isSalesTransaction ? curyTranCost : 0m;
					tranFromIN.CreditAmt = isSalesTransaction ? trancost.TranCost : 0m;

					tranFromIN.TranType = n.TranType;
					tranFromIN.TranClass = GLTran.tranClass.ShippedNotInvoiced;
					tranFromIN.RefNbr = n.RefNbr;
					tranFromIN.InventoryID = trancost.InventoryID;
					tranFromIN.Qty = isSalesTransaction ? -trancost.Qty : trancost.Qty;
					tranFromIN.UOM = intran.UOM;
					tranFromIN.TranDesc = intran.TranDesc;
					tranFromIN.TranDate = n.TranDate;
					tranFromIN.ProjectID = (trancost.InvtMult == (short)1) ? PM.ProjectDefaultAttribute.NonProject() : intran.ProjectID;
					tranFromIN.TaskID = (trancost.InvtMult == (short)1) ? null : intran.TaskID;
					tranFromIN.CostCodeID = intran.CostCodeID;
					tranFromIN.Released = true;
					tranFromIN.TranLineNbr = (tranFromIN.SummPost == true) ? null : n.LineNbr;

					Base.InsertInvoiceDetailsINTranCostTransaction(je, tranFromIN,
						new GLTranInsertionContext { ARRegisterRecord = ardoc, ARTranRecord = n, INTranRecord = intran, INTranCostRecord = trancost });
				}
			}
		}

		public virtual void HandleARTranCostOrig(ARTran n, bool tranCostSet)
		{
			if (n.InventoryID != null && (n.LineType.IsIn(null, SOLineType.MiscCharge) || n.LineType.IsIn(SOLineType.Inventory, SO.SOLineType.NonInventory) && !tranCostSet))
			{
				//TO DO: review this part and add more accurate cost selection conditions (INItemSite?)
				PXResult<IN.InventoryItem, IN.INItemSite> result = (PXResult<IN.InventoryItem, IN.INItemSite>)PXSelectJoin<IN.InventoryItem,
					LeftJoin<IN.INItemSite, On<IN.INItemSite.inventoryID, Equal<IN.InventoryItem.inventoryID>,
					And<IN.INItemSite.siteID, Equal<Required<IN.INItemSite.siteID>>>>>,
					Where<IN.InventoryItem.inventoryID, Equal<Required<IN.InventoryItem.inventoryID>>>>.SelectSingleBound(Base, null, n.SiteID, n.InventoryID);
				if (result != null)
				{
					IN.InventoryItem item = (IN.InventoryItem)result;
					IN.INItemSite itemSite = (IN.INItemSite)result;

					bool? isStockItem = SOShipLine.PK.Find(Base, n.SOShipmentNbr, n.SOShipmentLineNbr)?.IsStockItem ??
						SOLine.PK.Find(Base, n.SOOrderType, n.SOOrderNbr, n.SOOrderLineNbr)?.IsStockItem ?? item.StkItem;

					if (isStockItem == true)
					{
						if (itemSite?.TranUnitCost != null)
						{
							n.TranCostOrig = n.BaseQty * itemSite.TranUnitCost;
						}
						else
						{
							INItemCost itemCost = PXSelectReadonly<INItemCost,
								Where<INItemCost.inventoryID, Equal<Required<ARTran.inventoryID>>,
									And<INItemCost.curyID, EqualBaseCuryID<Current<ARRegister.branchID>>>>>
								.Select(Base, n.InventoryID);
							if (itemCost?.TranUnitCost != null)
							{
								n.TranCostOrig = n.BaseQty * itemCost.TranUnitCost;
							}
						}

						if(n.BaseQty == 0m)
							n.IsTranCostFinal = true;
					}
					else if ((n.SOShipmentType != SOShipmentType.DropShip) || (n.LineType == SOLineType.MiscCharge))
					{
						if (n.AccrueCost == true && n.AccruedCost != null)
						{
							n.TranCost = n.AccruedCost;
							n.TranCostOrig = n.AccruedCost;
							n.IsTranCostFinal = true;
						}
						else
						{
							var branchID = Branch.PK.Find(Base, n.BranchID);
							var itemCurySettings = InventoryItemCurySettings.PK.Find(Base, item.InventoryID, branchID.BaseCuryID);
							decimal stdCost = (itemCurySettings?.StdCost ?? 0m);

							if (item.KitItem == true && PXAccess.FeatureInstalled<FeaturesSet.kitAssemblies>() && this.SOSetup.Current != null)
							{
								switch (this.SOSetup.Current.SalesProfitabilityForNSKits)
								{
									case SalesProfitabilityNSKitMethod.NSKitStandardCostOnly:
										n.TranCost += n.BaseQty * stdCost;
										n.TranCostOrig = n.TranCost;
										n.IsTranCostFinal = true;
										break;
									case SalesProfitabilityNSKitMethod.NSKitStandardAndStockComponentsCost:
										n.TranCost += n.BaseQty * stdCost;
										n.TranCostOrig = n.TranCost;
										n.IsTranCostFinal = HasStockComponents(n);
										break;
									case SalesProfitabilityNSKitMethod.StockComponentsCostOnly:
										n.IsTranCostFinal = HasStockComponents(n);
										break;
								}
							}
							else
							{
								n.TranCost += n.BaseQty * stdCost;
								n.TranCostOrig = n.TranCost;
								n.IsTranCostFinal = true;
							}
						}
					}
				}
			}
		}

		public virtual bool HasStockComponents(ARTran n)
		{
			return (n.IsTranCostFinal == true
					|| (PXSelect<SOShipLineSplit, Where<SOShipLineSplit.shipmentNbr, Equal<Current<ARTran.sOShipmentNbr>>,
					And<SOShipLineSplit.lineNbr, Equal<Current<ARTran.sOShipmentLineNbr>>,
					And<SOShipLineSplit.isStockItem, Equal<True>>>>>.SelectSingleBound(Base, new object[] { n }).Count() == 0
					&& PXSelect<SOLineSplit, Where<SOLineSplit.orderType, Equal<Current<ARTran.sOOrderType>>,
					And<SOLineSplit.orderNbr, Equal<Current<ARTran.sOOrderNbr>>,
					And<SOLineSplit.lineNbr, Equal<Current<ARTran.sOOrderLineNbr>>,
					And<SOLineSplit.isStockItem, Equal<True>>>>>>.SelectSingleBound(Base, new object[] { n }).Count() == 0));
		}
	}
}
