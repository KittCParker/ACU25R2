using PX.Data;
using System;
using PX.Data.EP;
using PX.SM;
using PX.Commerce.Core;

namespace PX.Commerce.Objects
{
	#region UploadFileWithIDSelectorExt
	/// <summary>
	/// DAC extension of UploadFileWithIDSelector to add additional attributes.
	/// </summary>
	[PXNonInstantiatedExtension]
	public sealed class BCUploadFileWithIDSelectorExt : PXCacheExtension<UploadFileWithIDSelector>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }

		#region FileID
		/// <summary>
		/// <inheritdoc cref="UploadFileWithIDSelector.FileID"/>
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public Guid? FileID { get; set; }
		#endregion
	}
	#endregion
}
