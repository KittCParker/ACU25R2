using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.CA
{
	[PXHidden]
	public class CABankFeedUser : PXBqlTable, IBqlTable
	{
		public class PK : PrimaryKeyOf<CABankFeedUser>.By<externalUserID>
		{
			public static CABankFeedUser Find(PXGraph graph, string extUser, PKFindOptions options = PKFindOptions.None) => FindBy(graph, extUser, options);
		}

		#region ExternalUserID
		public abstract class externalUserID : PX.Data.BQL.BqlInt.Field<externalUserID> { }
		[PXDBString(50, IsUnicode = true, IsKey = true)]
		public virtual string ExternalUserID { get; set; }
		#endregion

		#region OrganizationID
		public abstract class organizationID : PX.Data.BQL.BqlInt.Field<organizationID> { }
		[PXDBInt]
		public int? OrganizationID { get; set; }
		#endregion

		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion

	}
}
