using PX.Data;
using PX.Objects.CR;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.PM
{
	/// <summary>
	/// Represents a billing address that is specified in the <see cref="PMProject">project</see> for billing purposes.
	/// These settings are initially populated with the information specified on the <strong>Billing Settings</strong> tab
	/// of the Customers (AR303000) form, but you can override any of the default settings.
	/// This record reflects changes made to the original <see cref="Address">address</see> record. The entities of this type are
	/// created and edited on the Projects (PM301000) form (which corresponds to the <see cref="ProjectEntry" /> graph)
	/// </summary>
	[Serializable]
	[PXCacheName(Messages.PMBillingAddress)]
	[PXBreakInheritance]
	[PXProjection(typeof(MappedSelect<PMBillingAddress,
		From<BqlTableMapper<PMProjectBillingAddress, PMProjectBillingAddressMapped>,
			Union<BqlTableMapper<PMCustomerBillingAddress, PMCustomerBillingAddressMapped>>>>))]
	public class PMBillingAddress : PMAddress, IBqlTable
	{
		#region Keys
		public new class PK : PrimaryKeyOf<PMBillingAddress>.By<addressID>
		{
			public static PMAddress Find(PXGraph graph, int? addressID, PKFindOptions options = PKFindOptions.None)
				=> FindBy(graph, addressID, options);
		}
		#endregion

		public new abstract class addressID : BqlInt.Field<addressID> { }
		public new abstract class customerID : BqlInt.Field<customerID> { }
		public new abstract class customerAddressID : BqlInt.Field<customerAddressID> { }
		public new abstract class isDefaultBillAddress : BqlBool.Field<isDefaultBillAddress> { }
		public new abstract class overrideAddress : BqlBool.Field<overrideAddress> { }
		public new abstract class revisionID : BqlInt.Field<revisionID> { }
		public new abstract class addressLine1 : BqlString.Field<addressLine1> { }
		public new abstract class addressLine2 : BqlString.Field<addressLine2> { }
		public new abstract class addressLine3 : BqlString.Field<addressLine3> { }
		public new abstract class city : BqlString.Field<city> { }
		public new abstract class countryID : BqlString.Field<countryID> { }
		public new abstract class state : BqlString.Field<state> { }
		public new abstract class postalCode : BqlString.Field<postalCode> { }
		public new abstract class noteID : BqlGuid.Field<noteID> { }
		public new abstract class isValidated : BqlBool.Field<isValidated> { }
	}

	[PXHidden]
	[Serializable]
	[PXProjection(typeof(SelectFrom<PMAddress>.Where<isDefaultBillAddress.IsEqual<False>>))]
	public class PMProjectBillingAddress : PMAddress
	{
	}

	public class PMProjectBillingAddressMapped : BqlFieldMapper<PMProjectBillingAddress, PMBillingAddress>
	{
	}

	[PXHidden]
	[Serializable]
	[PXBreakInheritance]
	[PXProjection(typeof(SelectFrom<Address>
		.InnerJoin<AR.Customer>.On<addressID.IsEqual<AR.Customer.defBillAddressID>>
		.InnerJoin<PMAddress>.On<AR.Customer.bAccountID.IsEqual<PMAddress.customerID>>
		.Where<PMAddress.isDefaultBillAddress.IsEqual<True>>))]
	public class PMCustomerBillingAddress : Address
	{
		#region ProjectAddressID
		public new abstract class projectAddressID : BqlInt.Field<projectAddressID> { }

		/// <inheritdoc cref="PMAddress.AddressID"/>
		[PXDBInt(BqlField = typeof(PMAddress.addressID))]
		public virtual int? ProjectAddressID
		{
			get;
			set;
		}
		#endregion

		#region IsDefaultBillAddress
		public new abstract class isDefaultBillAddress : BqlBool.Field<isDefaultBillAddress> { }

		/// <inheritdoc cref="PMAddress.IsDefaultAddress"/>
		[PXDBBool(BqlField = typeof(PMAddress.isDefaultBillAddress))]
		public virtual bool? IsDefaultBillAddress
		{
			get;
			set;
		}
		#endregion
	}

	public class PMCustomerBillingAddressMapped : BqlFieldMapper<PMCustomerBillingAddress, PMBillingAddress>
	{
		public PMCustomerBillingAddressMapped()
		{
			Map<PMAddress.addressID.EqualTo<PMCustomerBillingAddress.projectAddressID>>();
			Map<PMAddress.customerAddressID.EqualTo<Address.addressID>>();
			Map<PMAddress.customerID.EqualTo<Address.bAccountID>>();
		}
	}
}
