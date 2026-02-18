using System;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;

namespace PX.Objects.IN.DAC
{
	[Serializable]
	public class WarehouseReference : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<WarehouseReference>.By<siteID, portalSetupID>
		{
			public static WarehouseReference Find(PXGraph graph, int? siteID, string portalSetupID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, siteID, portalSetupID, options);
		}
		public static class FK
		{
			public class Site : INSite.PK.ForeignKeyOf<WarehouseReference>.By<siteID> { }
		}
		#endregion
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

		[PXDBInt(IsKey = true)]
		[PXUIField(Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? SiteID { get; set; }
		#endregion

		#region PortalSetupID
		public abstract class portalSetupID : PX.Data.BQL.BqlString.Field<portalSetupID> { }

		[PXDBString(256, IsKey = true)]
		[PXUIField(Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string PortalSetupID { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : Data.BQL.BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord, ForbidChangesOfPersistedRecords = true)]
		public virtual byte[] tstamp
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
		public virtual string CreatedByScreenID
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
		public virtual string LastModifiedByScreenID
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
