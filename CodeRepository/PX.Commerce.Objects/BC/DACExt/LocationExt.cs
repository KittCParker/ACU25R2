using PX.Data;
using System;
using PX.Objects.CR;
using PX.Data.EP;
using PX.Commerce.Core;

namespace PX.Commerce.Objects
{
	#region LocationExt
	/// <summary>
	/// DAC extension of Location to add additional attributes.
	/// </summary>
	public sealed class BCLocationExt : PXCacheExtension<Location>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		#region LocationCD
		/// <summary>
		/// <inheritdoc cref="Location.LocationCD"/>
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public String LocationCD { get; set; }
		/// <inheritdoc cref="LocationCD"/>
		public abstract class locationCD : PX.Data.BQL.BqlString.Field<locationCD> { }
		#endregion
		#region Descr
		/// <summary>
		/// <inheritdoc cref="Location.Descr"/>
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public String Descr { get; set; }
		/// <inheritdoc cref="Descr"/>
		public abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }
		#endregion
	}
	#endregion
}
