using PX.Data;
using PX.Objects.CS;
using System;
using System.Linq;

namespace PX.Objects.PM
{
	public class PMBillingContactAttribute : ContactAttribute
	{
		protected Type customerID;

		public PMBillingContactAttribute(Type SelectType, Type customerID)
			: base(typeof(PMBillingContact.contactID), typeof(PMBillingContact.isDefaultContact), SelectType)
		{
			this.customerID = customerID;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Graph.FieldVerifying.AddHandler<PMBillingContact.overrideContact>(Record_Override_FieldVerifying);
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
			var pmCache = sender.Graph.Caches[typeof(PMContact)];

			if (Convert.ToInt32(key) < 0)
			{
				var inserted = billingCache.Inserted
					.RowCast<PMBillingContact>()
					.Where(x => Equals(key, billingCache.GetValue(x, _RecordID)))
					.FirstOrDefault();
				if (inserted == null) return;

				var pmContact = pmCache.CreateCopy(inserted);
				pmContact = pmCache.Insert(pmContact);
				pmCache.Persist(PXDBOperation.Insert);
				pmCache.SetStatus(pmContact, PXEntryStatus.Notchanged);

				var id = (pmContact as PMContact).ContactID;

				_KeyToAbort = sender.GetValue(e.Row, _FieldOrdinal);
				sender.SetValue(e.Row, _FieldOrdinal, id);
				billingCache.Clear();
			}
			else
			{
				var updated = billingCache.Updated
					.RowCast<PMBillingContact>()
					.Where(x => Equals(key, billingCache.GetValue(x, _RecordID)))
					.FirstOrDefault();
				if (updated == null || updated.IsDefaultContact == true) return;

				var pmContact = pmCache.CreateCopy(updated);
				pmCache.Update(pmContact);
				billingCache.Clear();
			}
		}

		public override void DefaultRecord(PXCache sender, object DocumentRow, object Row)
		{
			DefaultContact<PMBillingContact, PMBillingContact.contactID>(sender, DocumentRow, Row);
		}
		public override void CopyRecord(PXCache sender, object DocumentRow, object SourceRow, bool clone)
		{
			CopyContact<PMBillingContact, PMBillingContact.contactID>(sender, DocumentRow, SourceRow, clone);
		}
		public override void Record_IsDefault_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
		}

		public virtual void Record_Override_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.NewValue = (e.NewValue == null ? e.NewValue : (bool?)e.NewValue == false);
			try
			{
				// Acuminator disable once PX1044 ChangesInPXCacheInEventHandlers [Depends on the implementation of base ContactAttribute]
				Contact_IsDefaultContact_FieldVerifying<PMBillingContact>(sender, e);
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
				PXUIFieldAttribute.SetEnabled<PMBillingContact.overrideContact>(sender, e.Row, sender.AllowUpdate);
			}
		}
	}
}
