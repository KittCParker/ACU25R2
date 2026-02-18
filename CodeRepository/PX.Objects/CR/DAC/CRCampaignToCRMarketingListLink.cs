using PX.Data;
using PX.Data.ReferentialIntegrity;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects.CR
{
	/// <summary>
	/// CRMarketing list included into CRCampaign
	/// </summary>
	[PXCacheName(Messages.CRCampaignToCRMarketingListLink)]
	public partial class CRCampaignToCRMarketingListLink : PXBqlTable, PX.Data.IBqlTable
	{
		#region Keys
		/// <summary>
		/// Primary Key
		/// </summary>
		public class PK : PrimaryKeyOf<CRCampaignToCRMarketingListLink>.By<campaignID, marketingListID>
		{
			public static CRCampaignToCRMarketingListLink Find(PXGraph graph, string campaignID, int marketingListID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, campaignID, marketingListID, options);
		}

		/// <summary>
		/// Foreign Keys
		/// </summary>
		public static class FK
		{
			/// <summary>
			/// Campaign FK
			/// </summary>
			public class Campaign : CR.CRCampaign.PK.ForeignKeyOf<CRCampaign>.By<campaignID> { }

			/// <summary>
			/// MarketingList FK
			/// </summary>
			public class MarketingList : CR.CRMarketingList.PK.ForeignKeyOf<CRMarketingList>.By<marketingListID> { }
		}
		#endregion

		#region SelectedForCampaign
		public new abstract class selectedForCampaign : PX.Data.BQL.BqlBool.Field<selectedForCampaign> { }

		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Selected")]
		public new virtual bool? SelectedForCampaign { get; set; }
		#endregion

		#region CampaignID
		public abstract class campaignID : PX.Data.BQL.BqlString.Field<campaignID> { }

		/// <summary>
		/// A reference to the <see cref="CRCampaign.campaignID"/>.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXDefault(typeof(Current<CRCampaign.campaignID>))]
		[PXUIField(DisplayName = Messages.CampaignID, Visibility = PXUIVisibility.SelectorVisible)]
		[PXParent(typeof(FK.Campaign))]
		public virtual String CampaignID { get; set; }
		#endregion

		#region MarketingListID
		public abstract class marketingListID : PX.Data.BQL.BqlInt.Field<marketingListID> { }

		/// <summary>
		/// A reference to the <see cref="CRMarketingList.marketingListID"/>.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXForeignReference(typeof(FK.MarketingList), ReferenceBehavior.Restrict)]
		[PXUIField(Visible = true)]
		public virtual Int32? MarketingListID { get; set; }
		#endregion

		#region LastUpdateDate
		public abstract class lastUpdateDate : PX.Data.BQL.BqlDateTime.Field<lastUpdateDate> { }

		/// <summary>
		/// The date of the last update of the marketing campaign members from the current list.
		/// </summary>
		[PXDBDate(PreserveTime = true, InputMask = "g")]
		[PXUIField(DisplayName = "Last Updated On", Visible = true, Enabled = false)]
		public virtual DateTime? LastUpdateDate { get; set; }
		#endregion
	}

	/// <exclude/>
	[PXHidden]
	[PXProjection(typeof(
			Select2<
				CRMarketingList,
			LeftJoin<CRCampaignToCRMarketingListLink,
				On<CRMarketingList.marketingListID, Equal<CRCampaignToCRMarketingListLink.marketingListID>,
				And<CRCampaignToCRMarketingListLink.campaignID, Equal<CurrentValue<CRCampaign.campaignID>>>>>>),
		Persistent = false)]
	public class CRMarketingListWithLinkToCRCampaign : CRMarketingList
	{
		#region SelectedForCampaign
		public abstract class selectedForCampaign : PX.Data.BQL.BqlBool.Field<selectedForCampaign> { }

		[PXDBBool(BqlField = typeof(CRCampaignToCRMarketingListLink.selectedForCampaign))]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? SelectedForCampaign { get; set; }
		#endregion

		#region CampaignID
		public abstract class campaignID : PX.Data.BQL.BqlString.Field<campaignID> { }

		/// <summary>
		/// A reference to the <see cref="CRCampaign.campaignID"/>.
		/// </summary>
		[PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC", BqlField = typeof(CRCampaignToCRMarketingListLink.campaignID))]
		[PXDefault(typeof(Current<CRCampaign.campaignID>))]
		[PXUIField(DisplayName = Messages.CampaignID, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String CampaignID { get; set; }
		#endregion

		#region LastUpdateDate
		public abstract class lastUpdateDate : PX.Data.BQL.BqlDateTime.Field<lastUpdateDate> { }

		/// <summary>
		/// The date of the last update of the marketing campaign members from the current list.
		/// </summary>
		[PXDBDate(PreserveTime = true, InputMask = "g", BqlField = typeof(CRCampaignToCRMarketingListLink.lastUpdateDate))]
		[PXUIField(DisplayName = "Last Updated On", Visible = true, Enabled = false)]
		public virtual DateTime? LastUpdateDate { get; set; }
		#endregion
	}
}
