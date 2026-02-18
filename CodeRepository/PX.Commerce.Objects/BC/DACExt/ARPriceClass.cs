using PX.Data;
using System;
using PX.Data.EP;
using PX.Objects.AR;
using PX.Commerce.Core;

namespace PX.Commerce.Objects
{
	#region BCARPriceClassExt
	/// <summary>
	/// DAC Extension of ARPriceClass to add additional attributes.
	/// </summary>
	[PXNonInstantiatedExtension]
	public sealed class BCARPriceClassExt : PXCacheExtension<ARPriceClass>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		#region PriceClassID
		/// <summary>
		/// <inheritdoc cref="ARPriceClass.PriceClassID"/>
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public string PriceClassID { get; set; }
		/// <inheritdoc cref="PriceClassID"/>
		public abstract class priceClassID : PX.Data.BQL.BqlString.Field<priceClassID> { }
		#endregion

		#region Description
		/// <summary>
		/// <inheritdoc cref="ARPriceClass.Description"/>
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
