using System;
using PX.Data;
using PX.Objects.GL;

namespace PX.Objects.SO
{
	public class SOLineSubAccountAttribute : SubAccountAttribute
	{
		public SOLineSubAccountAttribute(Type AccountType, Type BranchType, bool AccountAndBranchRequired = false)
			: base(typeof(Search<Sub.subID, Where<Match<Current<AccessInfo.userName>>>>), AccountType, BranchType, AccountAndBranchRequired) { }

		protected override void RelatedFieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
		{
			if (!sender.Graph.IsImportFromExcel)
				base.RelatedFieldUpdated(sender, e);
		}
	}
}
