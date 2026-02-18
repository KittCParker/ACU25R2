using PX.Common;
using PX.Data;
using System.Collections.Generic;

namespace PX.Objects.CA.BankFeed
{
	public class BankFeedShowCategoriesCustomInfo : IPXCustomInfo
	{
		private IEnumerable<BankFeedCategory> categoryList;
		public BankFeedShowCategoriesCustomInfo(IEnumerable<BankFeedCategory> categoryList)
		{
			this.categoryList = categoryList;
		}

		public void Complete(PXLongRunStatus status, PXGraph graph)
		{
			CABankFeedMaint bankFeedGraph = graph as CABankFeedMaint;
			if (bankFeedGraph == null || status != PXLongRunStatus.Completed) return;
			if (bankFeedGraph.BankFeedCategories.Cache.Cached.Count() > 0) return;

			foreach (BankFeedCategory item in categoryList)
			{
				bankFeedGraph.BankFeedCategories.Cache.Hold(item);
			}
			bankFeedGraph.BankFeedCategories.AskExt(true);
		}
	}
}
