using PX.Data;
using PX.Objects.CS;


namespace PX.Objects.CR
{
	public class CRCampaignClassMaint : PXGraph<CRCampaignClassMaint, CRCampaignType>
	{
		[PXViewName(Messages.CampaignClass)]
		public PXSelect<CRCampaignType>
			CampaignClass;

		[PXViewName(Messages.Attributes)]
		public CSAttributeGroupList<CRCampaignType, CRCampaign> Mapping;

		#region Cache Attached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Campaign Class ID", Visibility = PXUIVisibility.SelectorVisible)]
		protected virtual void CRCampaignType_TypeID_CacheAttached(PXCache sender)
		{
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Attribute")]
		protected virtual void _(Events.CacheAttached<CSAttributeGroup.attributeID> e) { }
		#endregion
	}
}
