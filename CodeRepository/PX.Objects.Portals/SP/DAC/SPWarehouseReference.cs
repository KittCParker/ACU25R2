using System;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.IN;

namespace PX.Objects.Portals
{
	[PXHidden]
	public class SPWarehouseReference : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<SPWarehouseReference>.By<siteID, portalID>
		{
			public static SPWarehouseReference Find(PXGraph graph, int? siteID, string portalID) => FindBy(graph, siteID, portalID);
		}
		public static class FK
		{
			public class Site : INSite.PK.ForeignKeyOf<SPWarehouseReference>.By<siteID> { }
			public class Portal : INSite.PK.ForeignKeyOf<SPPortal>.By<portalID> { }
		}
		#endregion

		#region PortalID
		public abstract class portalID : PX.Data.BQL.BqlInt.Field<portalID> { }

		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(SPPortal.portalID))]
		[PXParent(typeof(SelectFrom<SPPortal>
			.Where<SPPortal.portalID.IsEqual<SPWarehouseReference.portalID.FromCurrent>>))]
		[PXDBChildIdentity(typeof(SPPortal.portalID))]
		public virtual int? PortalID { get; set; }
		#endregion
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

		[PXDBInt(IsKey = true)]
		[PXForeignReference(typeof(FK.Site))]
		public virtual int? SiteID { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : Data.BQL.BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.FromRecord)]
		public virtual byte[]? tstamp
		{
			get;
			set;
		}
		#endregion
		#region CreatedByID
		public abstract class createdByID : Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID
		{
			get;
			set;
		}
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID]
		public virtual string? CreatedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
		public virtual string? LastModifiedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime
		{
			get;
			set;
		}
		#endregion
	}
}
