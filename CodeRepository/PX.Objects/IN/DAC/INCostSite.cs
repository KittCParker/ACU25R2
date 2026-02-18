using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;

namespace PX.Objects.IN
{
	[PXHidden]
	public class INCostSite : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<INCostSite>.By<costSiteID>
		{
			public static INCostSite Find(PXGraph graph, int? costSiteID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, costSiteID, options);
		}
		#endregion
		#region CostSiteID
		[PXDBIdentity]
		public virtual Int32? CostSiteID { get; set; }
		public abstract class costSiteID : BqlInt.Field<costSiteID> { }
		#endregion
		#region CostSiteType
		[PXDBForeignIdentityType]
		public virtual string CostSiteType { get; set; }
		public abstract class costSiteType : PX.Data.BQL.BqlString.Field<costSiteType> { }
		#endregion
		#region tstamp
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord, ForbidChangesOfPersistedRecords = true)]
		public virtual Byte[] tstamp { get; set; }
		public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }
		#endregion
	}
}
