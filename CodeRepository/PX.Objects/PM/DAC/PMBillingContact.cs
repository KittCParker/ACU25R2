using PX.Data;
using PX.Objects.CR;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a contact that is specified in the <see cref="PMProject">project</see>.
	/// A <see cref="PMContact"/> record is initially populated with the customer location's
	/// <see cref="Contact"/> and can be used to override the contact at the document level.
	/// This record reflects changes made to the original <see cref="Contact"/> record.
	/// The entities of this type are created and edited on the Projects (PM301000) form
	/// (which corresponds to the <see cref="ProjectEntry"/> graph).
	/// </summary>
	[Serializable]
	[PXCacheName(Messages.PMBillingContact)]
	[PXBreakInheritance]
	[PXProjection(typeof(MappedSelect<PMBillingContact,
		From<BqlTableMapper<PMProjectBillingContact, PMProjectBillingContactMapped>,
			Union<BqlTableMapper<PMCustomerBillingContact, PMCustomerBillingContactMapped>>>>))]
	public class PMBillingContact : PMContact
	{
		#region Keys
		public new class PK : PrimaryKeyOf<PMBillingContact>.By<contactID>
		{
			public static PMContact Find(PXGraph graph, int? contactID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, contactID, options);
		}
		#endregion

		public new abstract class contactID : BqlInt.Field<contactID> { }
		public new abstract class customerID : BqlInt.Field<customerID> { }
		public new abstract class customerContactID : BqlInt.Field<customerContactID> { }
		public new abstract class isDefaultContact : BqlBool.Field<isDefaultContact> { }
		public new abstract class overrideContact : BqlBool.Field<overrideContact> { }
		public new abstract class revisionID : BqlInt.Field<revisionID> { }
		public new abstract class title : BqlString.Field<title> { }
		public new abstract class salutation : BqlString.Field<salutation> { }
		public new abstract class attention : BqlString.Field<attention> { }
		public new abstract class fullName : BqlString.Field<fullName> { }
		public new abstract class email : BqlString.Field<email> { }
		public new abstract class fax : BqlString.Field<fax> { }
		public new abstract class faxType : BqlString.Field<faxType> { }
		public new abstract class phone1 : BqlString.Field<phone1> { }
		public new abstract class phone1Type : BqlString.Field<phone1Type> { }
		public new abstract class phone2 : BqlString.Field<phone2> { }
		public new abstract class phone2Type : BqlString.Field<phone2Type> { }
		public new abstract class phone3 : BqlString.Field<phone3> { }
		public new abstract class phone3Type : BqlString.Field<phone3Type> { }
		public new abstract class noteID : BqlGuid.Field<noteID> { }
	}

	[PXHidden]
	[Serializable]
	[PXProjection(typeof(SelectFrom<PMContact>.Where<isDefaultContact.IsEqual<False>>))]
	public class PMProjectBillingContact : PMContact
	{
	}

	public class PMProjectBillingContactMapped : BqlFieldMapper<PMProjectBillingContact, PMBillingContact>
	{
	}

	[PXHidden]
	[Serializable]
	[PXBreakInheritance]
	[PXProjection(typeof(SelectFrom<Contact>
		.InnerJoin<AR.Customer>.On<contactID.IsEqual<AR.Customer.defBillContactID>>
		.InnerJoin<PMContact>.On<AR.Customer.bAccountID.IsEqual<PMContact.customerID>>
		.Where<PMContact.isDefaultContact.IsEqual<True>>))]
	public class PMCustomerBillingContact : Contact
	{
		#region ProjectContactID
		public new abstract class projectContactID : BqlInt.Field<projectContactID> { }

		/// <inheritdoc cref="PMContact.ContactID"/>
		[PXDBInt(BqlField = typeof(PMContact.contactID))]
		public virtual int? ProjectContactID
		{
			get;
			set;
		}
		#endregion

		#region IsDefaultContact
		public new abstract class isDefaultContact : BqlBool.Field<isDefaultContact> { }

		/// <inheritdoc cref="PMContact.IsDefaultContact"/>
		[PXDBBool(BqlField = typeof(PMContact.isDefaultContact))]
		public virtual bool? IsDefaultContact
		{
			get;
			set;
		}
		#endregion
	}

	public class PMCustomerBillingContactMapped : BqlFieldMapper<PMCustomerBillingContact, PMBillingContact>
	{
		public PMCustomerBillingContactMapped()
		{
			Map<PMContact.contactID.EqualTo<PMCustomerBillingContact.projectContactID>>();
			Map<PMContact.customerContactID.EqualTo<Contact.contactID>>();
			Map<PMContact.customerID.EqualTo<Contact.bAccountID>>();
		}
	}
}
