using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.IN.DAC
{
	/// <exclude/>
	[PXHidden]
	public class InventorySearchIndex : PXBqlTable, IBqlTable
	{
		public class PK : PrimaryKeyOf<InventorySearchIndex>.By<inventoryID>
		{
			public static InventorySearchIndex Find(PXGraph graph, int? inventoryID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, inventoryID, options);
		}

		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		[PXDBInt(IsKey = true)]
		public virtual Int32? InventoryID { get; set; }
		#endregion

		#region IndexID
		public abstract class indexID : Data.BQL.BqlGuid.Field<indexID> { }

		[PXDBGuid]
		public virtual Guid? IndexID { get; set; }
		#endregion

		#region ContentIDDesc
		public abstract class contentIDDesc : Data.BQL.BqlString.Field<contentIDDesc> { }

		[PXDBText(IsUnicode = true)]
		public virtual string ContentIDDesc { get; set; }
		#endregion

		#region ContentAlternateID
		public abstract class contentAlternateID : Data.BQL.BqlString.Field<contentAlternateID> { }

		[PXDBText(IsUnicode = true)]
		public virtual string ContentAlternateID { get; set; }
		#endregion

		#region tstamp
		public abstract class Tstamp : Data.BQL.BqlByteArray.Field<Tstamp> { }

		[PXDBTimestamp()]
		public virtual byte[] tstamp { get; set; }
		#endregion

		#region Rank
		public abstract class rank : PX.Data.BQL.BqlInt.Field<rank> { }

		[PXInt]
		public virtual int? Rank { get; set; }
		#endregion
	}
}
