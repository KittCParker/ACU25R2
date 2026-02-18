using PX.Data;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.CacheExtensions
{
	/// <summary>
	/// Base Manufacturing Cache extension for <see cref="InventoryItem"/>
	/// </summary>
	public sealed class InventoryItemAMBaseExt : PXCacheExtension<InventoryItem>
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
