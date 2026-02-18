using PX.Data;
using PX.Objects.CS;
using System;
using System.Linq;

namespace PX.Objects.PM
{
	public class PMBillingAddressAttribute : AddressAttribute
	{
		protected Type customerID;

		public PMBillingAddressAttribute(Type SelectType, Type customerID)
			: base(typeof(PMBillingAddress.addressID), typeof(PMBillingAddress.isDefaultBillAddress), SelectType)
		{
			this.customerID = customerID;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Graph.FieldVerifying.AddHandler<PMBillingAddress.overrideAddress>(Record_Override_FieldVerifying);
		}

		public override void DefaultRecord(PXCache sender, object DocumentRow, object Row)
		{
			DefaultAddress<PMBillingAddress, PMBillingAddress.addressID>(sender, DocumentRow, Row);
		}

		public override void RowInserted(PXCache sender, PXRowInsertedEventArgs e)
		{
			if (customerID != null)
			{
				int? val = (int?)sender.GetValue(e.Row, customerID.Name);
				if (val != null)
				{
					base.RowInserted(sender, e);
				}
			}
		}

		public override void RowPersisting(PXCache sender, PXRowPersistingEventArgs e)
		{
			var key = sender.GetValue(e.Row, _FieldOrdinal);
			if (key == null) return;

			var billingCache = sender.Graph.Caches[_RecordType];
			var pmCache = sender.Graph.Caches[typeof(PMAddress)];

			if (Convert.ToInt32(key) < 0)
			{
				var inserted = billingCache.Inserted
					.RowCast<PMBillingAddress>()
					.Where(x => Equals(key, billingCache.GetValue(x, _RecordID)))
					.FirstOrDefault();
				if (inserted == null) return;

				var pmAddress = pmCache.CreateCopy(inserted);
				pmAddress = pmCache.Insert(pmAddress);
				pmCache.Persist(PXDBOperation.Insert);
				pmCache.SetStatus(pmAddress, PXEntryStatus.Notchanged);

				var id = (pmAddress as PMAddress).AddressID;

				_KeyToAbort = sender.GetValue(e.Row, _FieldOrdinal);
				sender.SetValue(e.Row, _FieldOrdinal, id);
				billingCache.Clear();
			}
			else
			{
				var updated = billingCache.Updated
					.RowCast<PMBillingAddress>()
					.Where(x => Equals(key, billingCache.GetValue(x, _RecordID)))
					.FirstOrDefault();
				if (updated == null || updated.IsDefaultAddress == true) return;

				var pmAddress = pmCache.CreateCopy(updated);
				pmCache.Update(pmAddress);
				billingCache.Clear();
			}
		}

		public override void CopyRecord(PXCache sender, object DocumentRow, object SourceRow, bool clone)
		{
			CopyAddress<PMBillingAddress, PMBillingAddress.addressID>(sender, DocumentRow, SourceRow, clone);
		}

		public override void Record_IsDefault_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
		}

		public virtual void Record_Override_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.NewValue = (e.NewValue == null ? e.NewValue : (bool?)e.NewValue == false);
			try
			{
				// Acuminator disable once PX1044 ChangesInPXCacheInEventHandlers [Depends on the implementation of base AddressAttribute]
				Address_IsDefaultAddress_FieldVerifying<PMBillingAddress>(sender, e);
			}
			finally
			{
				e.NewValue = (e.NewValue == null ? e.NewValue : (bool?)e.NewValue == false);
			}
		}

		protected override void Record_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			base.Record_RowSelected(sender, e);

			if (e.Row != null)
			{
				PXUIFieldAttribute.SetEnabled<PMBillingAddress.overrideAddress>(sender, e.Row, sender.AllowUpdate);
				PXUIFieldAttribute.SetEnabled<PMBillingAddress.isValidated>(sender, e.Row, false);
			}
		}
	}
}
