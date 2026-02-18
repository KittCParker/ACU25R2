using PX.Data;

namespace PX.Objects.PM
{
	public class ChangeOrderSearchableAttribute : PXSearchableAttribute
	{
		public ChangeOrderSearchableAttribute()
			: base(SM.SearchCategory.PM,
				Messages.ChangeOrderSearchTitle,
				new[] { typeof(PMChangeOrder.refNbr) },
				new[]
				{
					typeof(PMChangeOrder.description),
					typeof(PMChangeOrder.extRefNbr),
					typeof(PMChangeOrder.projectID),
					typeof(PMProject.contractCD),
					typeof(PMProject.description)
				})
		{
			NumberFields = new[] { typeof(PMChangeOrder.refNbr) };
			Line1Format = "{0:d}{1}{2}";
			Line1Fields = new[]
			{
				typeof(PMChangeOrder.date),
				typeof(PMChangeOrder.status),
				typeof(PMChangeOrder.projectID)
			};
			Line2Format = "{0}";
			Line2Fields = new[]
			{
				typeof(PMChangeOrder.description)
			};
			SelectForFastIndexing = typeof(Select2<PMChangeOrder,
				InnerJoin<PMProject, On<PMChangeOrder.projectID, Equal<PMProject.contractID>>>>);
			MatchWithJoin = typeof(InnerJoin<PMProject,
				On<PMProject.contractID, Equal<PMChangeOrder.projectID>>>);
		}
	}
}
