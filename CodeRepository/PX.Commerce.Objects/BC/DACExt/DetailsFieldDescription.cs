using PX.Commerce.Core;
using PX.CS;
using PX.Data;
using PX.Data.EP;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// DAC extension of CSAttribute to add additional attributes.
	/// </summary>
	public sealed class BCAttributeExt : PXCacheExtension<CSAttribute>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }
		#region Attribute ID
		/// <summary>
		/// <inheritdoc cref="CSAttribute.AttributeID"/>
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public string AttributeID { get; set; }
		/// <inheritdoc cref="AttributeID"/>
		public abstract class attributeID : PX.Data.BQL.BqlString.Field<attributeID> { }
		#endregion		
	}

	/// <summary>
	/// DAC extension of CSAttributeDetail to add additional attributes.
	/// </summary>
	public sealed class BCAttributeValueExt : PXCacheExtension<CSAttributeDetail>
	{
		public static bool IsActive() { return CommerceFeaturesHelper.CommerceEdition; }
		#region Value ID
		/// <summary>
		/// <inheritdoc cref="CSAttributeDetail.ValueID"/>
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXFieldDescription]
		public string ValueID { get; set; }
		/// <inheritdoc cref="ValueID"/>
		public abstract class valueID : PX.Data.BQL.BqlString.Field<valueID> { }
		#endregion
	}
}
