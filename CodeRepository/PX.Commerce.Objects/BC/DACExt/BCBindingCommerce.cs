using System;
using PX.Data;
using PX.Objects.GL;
using PX.Commerce.Core;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// DAC Extension of BCBinding to add additional properties.
	/// </summary>
	[Serializable]
	[PXNonInstantiatedExtension]
	public sealed class BCBindingCommerce : PXCacheExtension<BCBinding>
	{
		public static bool IsActive() { return true; }

		#region Keys
		public static class FK
		{
			public class BindingsBranch : Branch.PK.ForeignKeyOf<BCBinding>.By<branchID> { }
		}
		#endregion

		#region BranchID
		// Acuminator disable once PX1030 PXDefaultIncorrectUse [Need to check if it empty while Persisting]
		/// <summary>
		/// The branch associated with binding.
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[Branch(typeof(AccessInfo.branchID))]
		[PXDefault(typeof(AccessInfo.branchID))]
		public int? BranchID { get; set; }
		/// <inheritdoc cref="BranchID"/>
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }
		#endregion
	}
}
