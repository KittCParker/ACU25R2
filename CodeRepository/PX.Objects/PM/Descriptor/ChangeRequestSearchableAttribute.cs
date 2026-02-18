using PX.Data;

namespace PX.Objects.PM
{
	public class ChangeRequestSearchableAttribute : PXSearchableAttribute
	{
		public ChangeRequestSearchableAttribute() : base(
			SM.SearchCategory.PM,
			Messages.ChangeRequestSearchTitle,
			new[] { typeof(PMChangeRequest.refNbr) },
			new[]
			{
				typeof(PMChangeRequest.description),
				typeof(PMChangeRequest.extRefNbr),
				typeof(PMChangeRequest.extRefNbr),
				typeof(PMChangeRequest.projectID),
				typeof(PMProject.contractCD),
				typeof(PMProject.description)
			})
		{
			NumberFields = new[] { typeof(PMChangeRequest.refNbr) };
			Line1Format = "{0:d}{1}{2}";
			Line1Fields = new[]
			{
				typeof(PMChangeRequest.date),
				typeof(PMChangeRequest.status),
				typeof(PMChangeRequest.projectID)
			};
			Line2Format = "{0}";
			Line2Fields = new[]
			{
				typeof(PMChangeRequest.description)
			};
			SelectForFastIndexing = typeof(Select2<PMChangeRequest,
				InnerJoin<PMProject, On<PMChangeRequest.projectID, Equal<PMProject.contractID>>>>);
			MatchWithJoin = typeof(InnerJoin<PMProject,
				On<PMProject.contractID, Equal<PMChangeRequest.projectID>>>);
		}
	}
}
