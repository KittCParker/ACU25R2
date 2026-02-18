using PX.Data;
using PX.Data.BQL;
using System;
using PX.Data.ReferentialIntegrity.Attributes;

namespace PX.Objects.Localizations.GB.HMRC.DAC
{
	/// <summary>
	/// Business account that is used to file VAT with the MTD (Making Tax Digital) application.
	/// </summary>
	[Serializable()]
	[PXCacheName("MTD External Application")]
	public partial class BAccountMTDApplication : PXBqlTable, IBqlTable
	{
		/// <summary>
		/// Primary key
		/// </summary>
		public class PK : PrimaryKeyOf<BAccountMTDApplication>.By<bAccountID>
		{
			public static BAccountMTDApplication Find(PXGraph graph, int? bAccountID) => FindBy(graph, bAccountID);
		}

		#region ApplicationID
		/// <summary>
		/// Application ID
		/// </summary>
		[PXDBInt]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "MTD External Application")]
		public int? ApplicationID { get; set; }
		public abstract class applicationID : PX.Data.BQL.BqlInt.Field<applicationID> { }
		#endregion

		#region BAccountID
		/// <summary>
		/// Business account ID
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Null)]		
		public int? BAccountID { get; set; }
		public abstract class bAccountID : BqlInt.Field<bAccountID> { }
		#endregion
	}
}
