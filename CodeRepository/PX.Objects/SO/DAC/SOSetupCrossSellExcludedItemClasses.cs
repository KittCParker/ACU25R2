using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.EP;
using PX.Objects.IN;
using System;

namespace PX.Objects.SO
{
	/// <exclude/>
	[PXCacheName(Messages.SOSetupCrossSellExcludedItemClasses, PXDacType.Config)]
	public class SOSetupCrossSellExcludedItemClasses : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<SOSetupCrossSellExcludedItemClasses>.By<itemClassID>
		{
			public static SOSetupCrossSellExcludedItemClasses Find(PXGraph graph, int? itemClassID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, itemClassID, options);
		}

		public static class FK
		{
			public class ItemClassID : INItemClass.PK.ForeignKeyOf<SOSetupCrossSellExcludedItemClasses>.By<itemClassID> { }

		}
		#endregion

		#region ItemClassID
		[PXDBInt(IsKey = true)]
		[PXSelector(typeof(Search<INItemClass.itemClassID>), typeof(INItemClass.itemClassCD), typeof(INItemClass.descr), SubstituteKey = typeof(INItemClass.itemClassCD))]
		[PXUIField(DisplayName = "Class ID", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual int? ItemClassID { get; set; }
		public abstract class itemClassID : BqlInt.Field<itemClassID> { }
		#endregion

		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord)]
		public virtual Byte[] tstamp { get; set; }
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID()]
		public virtual String CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
	}
}

