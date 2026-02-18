using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.PR
{
	/// <summary>
	/// Stores the unique Tax Registration ID linked to companies and branches.
	/// </summary>
	[PXCacheName(Messages.PRTaxRegistration)]
	[Serializable]
	public class PRTaxRegistration : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PRTaxRegistration>.By<taxRegistrationID>
		{
			public static PRTaxRegistration Find(PXGraph graph, string taxRegistrationID, PKFindOptions options = PKFindOptions.None) =>
				FindBy(graph, taxRegistrationID, options);
		}
		#endregion

		#region TaxRegistrationID
		/// <summary>
		/// The Tax Registration ID.
		/// </summary>
		[PXDBString(50, IsKey = true, IsUnicode = true)]
		[PXUIField(DisplayName = "EIN")]
		public virtual String TaxRegistrationID { get; set; }
		public abstract class taxRegistrationID : PX.Data.BQL.BqlString.Field<taxRegistrationID> { }
		#endregion

		#region Entities
		/// <summary>
		/// List of companies/branches that share the same Tax Registration ID.
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Company/Branch")]
		public virtual String Entities { get; set; }
		public abstract class entities : PX.Data.BQL.BqlString.Field<entities> { }
		#endregion

		#region System Columns
		#region TStamp
		public abstract class tStamp : PX.Data.BQL.BqlByteArray.Field<tStamp> { }
		[PXDBTimestamp]
		public virtual byte[] TStamp { get; set; }
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#endregion
	}
}
