using System;
using PX.Data;

namespace PX.Objects.CR
{

	[Serializable]
	[PXHidden]
	public class CRMassMailPrepare : PXBqlTable, IBqlTable
	{
		#region CampaignUpdateListMembers

		public abstract class campaignUpdateListMembers : PX.Data.BQL.BqlBool.Field<campaignUpdateListMembers> { }

		[PXBool]
		[PXUIField(DisplayName = "Update List Members in the Campaign Before Sending", Visibility = PXUIVisibility.SelectorVisible)]
		[PXDefault(true)]
		public virtual bool? CampaignUpdateListMembers { get; set; }

		#endregion
	}
}