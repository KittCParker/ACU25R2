using System;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	/// <summary>
	/// Attribute for address field.
	/// </summary>
	public class PMAddressAttribute : AddressAttribute
	{
		protected Type customerID;

		/// <summary>
		/// Internaly, it expects PMAddress as a IAddress type.
		/// </summary>
		/// <param name="SelectType">Must have type IBqlSelect. This select is used for both selecting <br/>
		/// a source Address record from which AR address is defaulted and for selecting default version of POAddress, <br/>
		/// created  from source Address (having  matching ContactID, revision and IsDefaultContact = true) <br/>
		/// if it exists - so it must include both records. See example above. <br/>
		/// </param>
		public PMAddressAttribute(Type SelectType, Type customerID)
			: base(typeof(PMAddress.addressID), typeof(PMAddress.isDefaultBillAddress), SelectType)
		{
			this.customerID = customerID;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Graph.FieldVerifying.AddHandler<PMAddress.overrideAddress>(Record_Override_FieldVerifying);
		}

		public override void DefaultRecord(PXCache sender, object DocumentRow, object Row)
		{
			DefaultAddress<PMAddress, PMAddress.addressID>(sender, DocumentRow, Row);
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
		public override void CopyRecord(PXCache sender, object DocumentRow, object SourceRow, bool clone)
		{
			CopyAddress<PMAddress, PMAddress.addressID>(sender, DocumentRow, SourceRow, clone);
		}

		public override void Record_IsDefault_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
		}

		public virtual void Record_Override_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.NewValue = (e.NewValue == null ? e.NewValue : (bool?)e.NewValue == false);
			try
			{
				Address_IsDefaultAddress_FieldVerifying<PMAddress>(sender, e);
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
				PXUIFieldAttribute.SetEnabled<PMAddress.overrideAddress>(sender, e.Row, sender.AllowUpdate);
				PXUIFieldAttribute.SetEnabled<PMAddress.isValidated>(sender, e.Row, false);
			}
		}
	}

	/// <summary>
	/// Attribute for shipping address field.
	/// </summary>
	public class PMShippingAddressAttribute : AddressAttribute
	{
		protected Type customerID;

		public PMShippingAddressAttribute(Type SelectType, Type customerID)
			: base(typeof(PMShippingAddress.addressID), typeof(PMShippingAddress.isDefaultBillAddress), SelectType)
		{
			this.customerID = customerID;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Graph.FieldVerifying.AddHandler<PMShippingAddress.overrideAddress>(Record_Override_FieldVerifying);
		}

		public override void DefaultRecord(PXCache sender, object DocumentRow, object Row)
		{
			DefaultAddress<PMShippingAddress, PMShippingAddress.addressID>(sender, DocumentRow, Row);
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
		public override void CopyRecord(PXCache sender, object DocumentRow, object SourceRow, bool clone)
		{
			CopyAddress<PMShippingAddress, PMShippingAddress.addressID>(sender, DocumentRow, SourceRow, clone);
		}

		public override void Record_IsDefault_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
		}

		public virtual void Record_Override_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.NewValue = (e.NewValue == null ? e.NewValue : (bool?)e.NewValue == false);
			try
			{
				Address_IsDefaultAddress_FieldVerifying<PMShippingAddress>(sender, e);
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
				PXUIFieldAttribute.SetEnabled<PMShippingAddress.overrideAddress>(sender, e.Row, sender.AllowUpdate);
				PXUIFieldAttribute.SetEnabled<PMShippingAddress.isValidated>(sender, e.Row, false);
			}
		}
	}

	/// <summary>
	/// Attribute for contact field.
	/// </summary>
	public class PMContactAttribute : ContactAttribute
	{
		protected Type customerID;

		/// <summary>
		/// Ctor. Internaly, it expects PMContact as a IContact type
		/// </summary>
		/// <param name="SelectType">Must have type IBqlSelect. This select is used for both selecting <br/>
		/// a source Contact record from which AR Contact is defaulted and for selecting version of PMContact, <br/>
		/// created from source Contact (having  matching ContactID, revision and IsDefaultContact = true).<br/>
		/// - so it must include both records. See example above. <br/>
		/// </param>
		public PMContactAttribute(Type SelectType, Type customerID)
			: base(typeof(PMContact.contactID), typeof(PMContact.isDefaultContact), SelectType)
		{
			this.customerID = customerID;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Graph.FieldVerifying.AddHandler<PMContact.overrideContact>(Record_Override_FieldVerifying);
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

		public override void DefaultRecord(PXCache sender, object DocumentRow, object Row)
		{
			DefaultContact<PMContact, PMContact.contactID>(sender, DocumentRow, Row);
		}
		public override void CopyRecord(PXCache sender, object DocumentRow, object SourceRow, bool clone)
		{
			CopyContact<PMContact, PMContact.contactID>(sender, DocumentRow, SourceRow, clone);
		}
		public override void Record_IsDefault_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
		}

		public virtual void Record_Override_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.NewValue = (e.NewValue == null ? e.NewValue : (bool?)e.NewValue == false);
			try
			{
				Contact_IsDefaultContact_FieldVerifying<PMContact>(sender, e);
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
				PXUIFieldAttribute.SetEnabled<PMContact.overrideContact>(sender, e.Row, sender.AllowUpdate);
			}
		}
	}

	/// <summary>
	/// Attribute for shipping contact field.
	/// </summary>
	public class PMShippingContactAttribute : ContactAttribute
	{
		protected Type customerID;

		public PMShippingContactAttribute(Type SelectType, Type customerID)
			: base(typeof(PMShippingContact.contactID), typeof(PMShippingContact.isDefaultContact), SelectType)
		{
			this.customerID = customerID;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
			sender.Graph.FieldVerifying.AddHandler<PMShippingContact.overrideContact>(Record_Override_FieldVerifying);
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

		public override void DefaultRecord(PXCache sender, object DocumentRow, object Row)
		{
			DefaultContact<PMShippingContact, PMShippingContact.contactID>(sender, DocumentRow, Row);
		}
		public override void CopyRecord(PXCache sender, object DocumentRow, object SourceRow, bool clone)
		{
			CopyContact<PMShippingContact, PMShippingContact.contactID>(sender, DocumentRow, SourceRow, clone);
		}
		public override void Record_IsDefault_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
		}

		public virtual void Record_Override_FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			e.NewValue = (e.NewValue == null ? e.NewValue : (bool?)e.NewValue == false);
			try
			{
				Contact_IsDefaultContact_FieldVerifying<PMShippingContact>(sender, e);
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
				PXUIFieldAttribute.SetEnabled<PMShippingContact.overrideContact>(sender, e.Row, sender.AllowUpdate);
			}
		}
	}
}
