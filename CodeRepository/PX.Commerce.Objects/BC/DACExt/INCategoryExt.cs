using PX.Data;
using System;
using PX.Data.EP;
using PX.Objects.IN;
using PX.Commerce.Core;

namespace PX.Commerce.Objects
{
	#region INCategoryExt
	/// <summary>
    	/// DAC extension of CSAttribute to add additional attributes.
    	/// </summary>
	[PXNonInstantiatedExtension]
	public sealed class BCINCategoryExt : PXCacheExtension<INCategory>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		#region CategoryID
		/// <summary>
        /// <inheritdoc cref="INCategory.CategoryID"/>
        /// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public int? CategoryID { get; set; }
		/// <inheritdoc cref="CategoryID"/>
		public abstract class categoryID : PX.Data.BQL.BqlInt.Field<categoryID> { }
		#endregion

		#region Description
		/// <summary>
		/// <inheritdoc cref="INCategory.Description"/>
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public String Description { get; set; }
		/// <inheritdoc cref="Description"/>
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		#endregion
	}
	#endregion
}
