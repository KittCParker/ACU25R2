using System;
using System.Collections;

using PX.Data;
using PX.Data.BQL.Fluent;
using PX.SM;

namespace PX.Objects.Portals
{
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
	public sealed class PortalWikiPageSelectorAttribute : PXCustomSelectorAttribute
	{
		private bool checkRights = true;

		public bool CheckRights
		{
			get
			{
				return checkRights;
			}
			set
			{
				checkRights = value;
			}
		}

		public PortalWikiPageSelectorAttribute() : base(typeof(WikiPage.pageID), new Type[] { typeof(WikiPage.name), typeof(WikiPage.title) })
		{
			Headers = new string[] { "Name", "Title" };
			SubstituteKey = typeof(WikiPage.name);
			DescriptionField = typeof(WikiPage.title);
		}

		public IEnumerable GetRecords()
		{
			var wikis = SelectFrom<WikiPage>
				.Where<WikiPage.folder.IsNotEqual<True>
					.And<WikiPage.statusID.IsEqual<WikiPageStatus.published>>>.View.Select(_Graph);

			foreach (WikiPage article in wikis)
			{
				if (article.PageID != null)
				{
					PXSiteMapNode node = PXSiteMap.WikiProvider.FindSiteMapNodeFromKey(article.PageID.Value);
					article.Title = node == null ? article.Name : node.Title;
					if (!string.IsNullOrEmpty(article.Name) && (!this.CheckRights || PXSiteMap.WikiProvider.GetAccessRights(article.PageID.Value) >= PXWikiRights.Select))
					{
						yield return article;
					}
				}
			}
		}
	}

}
