using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Data.BQL.Fluent;

namespace PX.Objects.Localizations.CA
{
	public class APInvoiceEntryExt : PXGraphExtension<APInvoiceEntry>
	{
		public PXSelect<APTran,
		Where<
			APTran.tranType, Equal<APRetainageInvoice.origDocType>,
			And<APTran.refNbr, Equal<APRetainageInvoice.origRefNbr>>>>
		RetainageTransactions;
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		#region APInvoice Events
		protected virtual void APInvoice_BranchID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			APInvoice row = e.Row as APInvoice;
			sender.SetValueExt<APInvoice.termsID>(row, row.TermsID);
		}

		protected virtual void APTran_T5018Service_FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			APTran apTran = (APTran)e.Row;
			if (apTran == null) return;

			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(this.Base))
			{
				if (apTran.InventoryID == null)
				{
					e.NewValue = true;
				}
				else
				{
					InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(Base, apTran.InventoryID);
					InventoryItemExt itemExt = PXCache<InventoryItem>.GetExtension<InventoryItemExt>(item);

					if (item.StkItem == true)
					{
						e.NewValue = false;
					}
					else
					{
						e.NewValue = itemExt.T5018Service;
					}
				}
			}
		}

		protected virtual void APTran_InventoryID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			APTran apTran = (APTran)e.Row;
			if (apTran == null) return;

			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(this.Base))
			{
				APTranExt tranExt = PXCache<APTran>.GetExtension<APTranExt>(apTran);
				if (apTran.InventoryID == null)
				{
					sender.SetValueExt<APTranExt.t5018Service>(e.Row, true);
				}
				else
				{
					InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(Base, apTran.InventoryID);
					InventoryItemExt itemExt = PXCache<InventoryItem>.GetExtension<InventoryItemExt>(item);
					if (item.StkItem == true)
					{
						sender.SetValueExt<APTranExt.t5018Service>(e.Row, false);
					}
					else
					{
						sender.SetValueExt<APTranExt.t5018Service>(e.Row, itemExt.T5018Service);
					}
				}
			}
		}

		protected virtual void APInvoice_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			APInvoice apInvoice = (APInvoice)e.Row;
			if (apInvoice == null) return;

			PXUIFieldAttribute.SetVisible<APTranExt.t5018Service>(Base.Transactions.Cache, null, false);
			PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, null, false);

			bool isPPM = apInvoice.DocType == APDocType.Prepayment;
			bool isRetainageBill = apInvoice.DocType == APDocType.Invoice && apInvoice.OrigRefNbr != null;
			bool isRetainagePayByLine = apInvoice.PaymentsByLinesAllowed ?? false;

			bool vendorT5018 = false;

			if (apInvoice.VendorID != null)
			{
				Vendor vendor = PXSelect<Vendor, Where<Vendor.bAccountID,
					Equal<Required<Vendor.bAccountID>>>>.Select(Base, apInvoice.VendorID);

				if (vendor == null) return;

				CanadianVendor canadianVendor = CanadianVendor.PK.Find(this.Base, vendor.BAccountID);
				if (canadianVendor == null) return;

				if (canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.T5018)
				{
					vendorT5018 = true;
				}
			}

			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(this.Base)
				&& vendorT5018 && !isPPM && !(isRetainageBill && !isRetainagePayByLine))
			{
				PXUIFieldAttribute.SetVisible<APTranExt.t5018Service>(Base.Transactions.Cache, null, true);

				bool letEdit;

				foreach (APTran tran in Base.Transactions.Select())
				{
					letEdit = true;

					if (tran.InventoryID != null)
					{
						InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(Base, tran.InventoryID);
						if (item.StkItem == true)
							letEdit = false;
					}

					if (isRetainageBill) { letEdit = false; }

					if (letEdit)
					{
						PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, tran, true);

						if (Base.Transactions.Cache.AllowUpdate == false)
						{
							Base.Transactions.Cache.AllowUpdate = true;
							PXUIFieldAttribute.SetEnabled(Base.Transactions.Cache, null, false);
							PXUIFieldAttribute.SetEnabled(Base.Transactions.Cache, nameof(APTranExt.t5018Service), true);
						}
					}
					else
					{
						PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, tran, isEnabled: false);
					}
				}
			}
		}

		protected virtual void APInvoice_RowPersisted(PXCache cache, PXRowPersistedEventArgs e)
		{
			APInvoice apInvoice = (APInvoice)e.Row;
			if (apInvoice == null) return;

			bool isMainBill = apInvoice.RetainageApply ?? false;
			bool isPayByLine = apInvoice.PaymentsByLinesAllowed ?? false;

			if (isMainBill)
			{
				APInvoice retainageInvoice = SelectFrom<APInvoice>.Where<APInvoice.origRefNbr.IsEqual<Data.BQL.@P.AsString>.
						And<APInvoice.origDocType.IsEqual<Data.BQL.@P.AsString>>>.
						View.Select(Base, apInvoice.RefNbr, apInvoice.DocType);

				if (retainageInvoice != null)
				{
					APTran retainageOneTran =
					SelectFrom<APTran>.
						Where<APTran.refNbr.IsEqual<Data.BQL.@P.AsString>.
						And<APTran.tranType.IsEqual<Data.BQL.@P.AsString>>>.
					View.Select(Base, retainageInvoice.RefNbr, retainageInvoice.DocType);
					bool hasT5018service = false;

					foreach (APTran tran in Base.Transactions.Select())
					{
						APTranExt tranExt = tran.GetExtension<APTranExt>();

						if (tranExt != null)
						{
							if (tranExt.T5018Service.HasValue)
							{
								if (isPayByLine)
								{
									APTran retainageTran =
									SelectFrom<APTran>.
										Where<APTran.refNbr.IsEqual<Data.BQL.@P.AsString>.
										And<APTran.tranType.IsEqual<Data.BQL.@P.AsString>>.
										And<APTran.lineNbr.IsEqual<Data.BQL.@P.AsInt>>>.
									View.Select(Base, retainageInvoice.RefNbr, retainageInvoice.DocType, tran.LineNbr);

									if (retainageTran != null)
									{
										APTranExt retainageTranExt = retainageTran.GetExtension<APTranExt>();
										if (retainageTranExt != null && retainageTranExt.T5018Service != tranExt.T5018Service)
										{
											retainageTranExt.T5018Service = tranExt.T5018Service;
											RetainageTransactions.Update(retainageTran);
										}
									}
								}
								else
								{
									if (tranExt.T5018Service.Value.Equals(true))
										hasT5018service = true;
								}
							}
						}
					}

					if (!isPayByLine)
					{
						APTranExt retainageOnlyTranExt = retainageOneTran.GetExtension<APTranExt>();
						retainageOnlyTranExt.T5018Service = hasT5018service;
						RetainageTransactions.Update(retainageOneTran);
					}
				}
			}
		}
		#endregion
	}
}
