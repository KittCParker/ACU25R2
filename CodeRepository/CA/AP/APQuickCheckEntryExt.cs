using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.AP.Standalone;

namespace PX.Objects.Localizations.CA
{
	public class APQuickCheckEntryExt : PXGraphExtension<APQuickCheckEntry>
	{
		#region IsActive

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		#endregion

		#region APQuickCheck Events
		protected virtual void APQuickCheck_BranchID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			APQuickCheck row = e.Row as APQuickCheck;
			sender.SetValueExt<APQuickCheck.termsID>(row, row.TermsID);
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

		protected virtual void APTran_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			APTran apTran = e.Row as APTran;
			if (apTran == null) return;

			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(this.Base))
			{
				APTranExt tranExt = PXCache<APTran>.GetExtension<APTranExt>(apTran);
				if (apTran.InventoryID == null)
				{
					PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, null, isEnabled: true);
				}
				else
				{
					InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>.Select(Base, apTran.InventoryID);
					InventoryItemExt itemExt = PXCache<InventoryItem>.GetExtension<InventoryItemExt>(item);
					if (item.StkItem == true)
					{
						PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, null, isEnabled: false);
					}
					else
					{
						PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, null, isEnabled: true);
					}
				}
			}
		}

		protected virtual void APQuickCheck_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			bool vendorT5018 = false;
			if (Base.CurrentDocument.Current.VendorID != null)
			{
				Vendor vendor = PXSelect<Vendor, Where<Vendor.bAccountID,
					Equal<Required<Vendor.bAccountID>>>>.Select(Base, Base.CurrentDocument.Current.VendorID);

				if (vendor == null) return;

				CanadianVendor canadianVendor = CanadianVendor.PK.Find(this.Base, vendor.BAccountID);
				if (canadianVendor == null) return;

				if (canadianVendor.CRAVendorReportingType == CanadianVendor.craVendorReportingType.T5018)
				{
					vendorT5018 = true;
				}
			}

			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(this.Base) && vendorT5018)
			{
				PXUIFieldAttribute.SetVisible<APTranExt.t5018Service>(Base.Transactions.Cache, null, true);
				PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, null, isEnabled: true);
			}
			else
			{
				PXUIFieldAttribute.SetVisible<APTranExt.t5018Service>(Base.Transactions.Cache, null, false);
				PXUIFieldAttribute.SetEnabled<APTranExt.t5018Service>(Base.Transactions.Cache, null, isEnabled: false);
			}
		}

		#endregion
	}
}
