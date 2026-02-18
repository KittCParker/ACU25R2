using PX.Commerce.Core;
using PX.Data;
using PX.Objects.AR;
using System;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// DAC extension of Customer to add additional properties.
	/// </summary>
	[Serializable]
	public sealed class CustomerExt : PXCacheExtension<Customer>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		#region CustomerCategory
		/// <summary>
		/// The customer category, indicating whether the customer is an individual or an organization.
		/// </summary>
		// Acuminator disable once PX1002 IncorrectTypeAttributeForListAttribute - Acuminator error
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[BCCustomerCategory]
		public string CustomerCategory { get; set; }
		///<inheritdoc cref="CustomerCategory"/>
		public abstract class customerCategory : PX.Data.BQL.BqlString.Field<customerCategory> { }
		#endregion

		#region IsGuestAccount
		/// <summary>
		/// Indicates whether the customer record is a Guest Customer used for importing guest orders.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		public bool? IsGuestCustomer { get; set; }
		///<inheritdoc cref="IsGuestCustomer"/>
		public abstract class isGuestCustomer : Data.BQL.BqlBool.Field<isGuestCustomer> { }
		#endregion
	}
}
