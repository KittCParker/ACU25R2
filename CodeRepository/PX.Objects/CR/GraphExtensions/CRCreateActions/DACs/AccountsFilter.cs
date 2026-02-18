using System;
using PX.Data;

namespace PX.Objects.CR.Extensions.CRCreateActions
{
	/// <exclude/>
	[Serializable]
	[PXHidden]
	public class AccountsFilter : PXBqlTable, IBqlTable, IClassIdFilter
	{
		#region BAccountID

		public abstract class bAccountID : PX.Data.BQL.BqlString.Field<bAccountID> { }

		[PXDefault]
		[PXDBString]
		[PXDimension(BAccountAttribute.DimensionName)]
		[PXUIField(DisplayName = "Business Account ID", Required = true)]
		public virtual string BAccountID { get; set; }

		#endregion

		#region AccountName

		public abstract class accountName : PX.Data.BQL.BqlString.Field<accountName> { }

		[PXDefault]
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Business Account Name", Required = true)]
		public virtual string AccountName { get; set; }

		#endregion

		#region AccountClass

		public abstract class accountClass : PX.Data.BQL.BqlString.Field<accountClass> { }

		[PXDBString(10, IsUnicode = true, InputMask = ">aaaaaaaaaa")]
		[PXUIField(DisplayName = "Business Account Class")]
		[PXSelector(typeof(CRCustomerClass.cRCustomerClassID), DescriptionField = typeof(CRCustomerClass.description))]
		public virtual string AccountClass { get; set; }

		string IClassIdFilter.ClassID => AccountClass;

		#endregion

		#region LinkContactToAccount

		public abstract class linkContactToAccount : PX.Data.BQL.BqlBool.Field<linkContactToAccount> { }

		[PXDBBool]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Link Contact to Account")]
		public virtual bool? LinkContactToAccount { get; set; }

		#endregion

		#region NeedToUse

		public abstract class needToUse : PX.Data.BQL.BqlBool.Field<needToUse> { }

		[PXBool]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(Visible = false)]
		public virtual bool? NeedToUse { get; set; }

		#endregion
	}
}
