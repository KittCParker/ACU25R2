using PX.Data;
using PX.Data.BQL;
using PX.Data.Descriptor.KeyValue.DAC;

namespace PX.Objects.CS.DacExtensions
{
	/// <summary>
	/// This cache extension is used to allow redirect to the Attributes screen by clicking on the AttributeID field in New UI
	/// </summary>>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public sealed class CSAddedAttributeExt : PXCacheExtension<CSAddedAttribute>
	{
		#region AttributeID
		public abstract class attributeID : BqlString.Field<attributeID>{}
		/// <inheritdoc cref="CSAddedAttribute.AttributeID"/>
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXSelectorAttribute))]
		[PXSelector(typeof(CSAttribute.attributeID))]
		public string AttributeID { get; set; }
		#endregion
	}
}
