using System;
using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.AM.CacheExtensions
{
	/// <summary>
	/// Manufacturing base extension of Item Class 
	/// </summary>
	public sealed class INItemClassAMBaseExt : PXCacheExtension<INItemClass>
    {
        public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturingBase>();

		#region IsProcessMFG
		/// <inheritdoc cref="IsProcessMFG"/>
		public abstract class isProcessMFG : PX.Data.BQL.BqlBool.Field<isProcessMFG> { }
 
		/// <summary>
		/// Is the document linked to the Process Manufacturing feature.
		/// </summary>
		[PXDBBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Process Manufacturing", Visible = false, Enabled = false)]
		public Boolean? IsProcessMFG { get; set; }
		#endregion

	}
}
