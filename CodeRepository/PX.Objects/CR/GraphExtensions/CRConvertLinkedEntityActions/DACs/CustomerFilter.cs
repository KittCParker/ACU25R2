using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AR;
using PX.Objects.CR.Extensions.CRCreateActions;

namespace PX.Objects.CR.Extensions.CRConvertLinkedEntityActions
{
	/// <exclude/>
	[Serializable]
	[PXHidden]
	public class CustomerFilter : PXBqlTable, IBqlTable, IClassIdFilter
	{
		#region AcctCD

		public abstract class acctCD : BqlString.Field<acctCD> { }

		// Acuminator disable once PX1030 PXDefaultIncorrectUse required filter value
		[PXDefault]
		[PXDimensionSelector("BIZACCT",
			typeof(Search<BAccount.acctCD>),
			typeof(BAccount.acctCD),
			DescriptionField = typeof(BAccount.acctName))]
		[PXUIField(DisplayName = "Customer ID", Enabled = false)]
		public virtual string AcctCD { get; set; }

		#endregion

		#region ClassID
		public abstract class classID : BqlString.Field<classID> { }

		// Acuminator disable once PX1030 PXDefaultIncorrectUse required filter value
		[PXString(10, IsUnicode = true, InputMask = ">aaaaaaaaaa")]
		[PXUIField(DisplayName = "Customer Class", Required = true)]
		[PXDefault(typeof(Search2<ARSetup.dfltCustomerClassID,
			InnerJoin<CustomerClass, On<CustomerClass.customerClassID, Equal<ARSetup.dfltCustomerClassID>>>,
			Where<CustomerClass.orgBAccountID, RestrictByUserBranches<Current<AccessInfo.userName>>>>))]
		[PXSelector(typeof(Search<CustomerClass.customerClassID,
			Where<CustomerClass.orgBAccountID, RestrictByUserBranches<Current<AccessInfo.userName>>, And<MatchUser>>>),
			CacheGlobal = true,
			DescriptionField = typeof(CustomerClass.descr))]
		public virtual string ClassID { get; set; }
		#endregion

		#region Email

		public abstract class email : BqlString.Field<email> { }

		// Acuminator disable once PX1030 PXDefaultIncorrectUse required filter value
		[PXDBEmail]
		[PXDefault]
		[PXUIField(DisplayName = "Customer Email", Required = false)]
		public virtual string Email { get; set; }

		#endregion

		#region WarningMessage

		public abstract class warningMessage : BqlString.Field<warningMessage> { }

		[PXString]
		[PXUIField(DisplayName = "", IsReadOnly = true)]
		public virtual string WarningMessage { get; set; }

		#endregion
	}
}
