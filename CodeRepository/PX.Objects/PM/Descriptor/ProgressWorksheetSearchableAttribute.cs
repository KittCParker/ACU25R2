using PX.Data;

namespace PX.Objects.PM
{
	public class ProgressWorksheetSearchableAttribute : PXSearchableAttribute
	{
		public ProgressWorksheetSearchableAttribute() : base(
			SM.SearchCategory.PM,
			Messages.ProgressWorksheetSearchTitle,
			new[] { typeof(PMProgressWorksheet.refNbr) },
			new[]
			{
				typeof(PMProgressWorksheet.description),
				typeof(PMProgressWorksheet.projectID),
				typeof(PMProject.contractCD),
				typeof(PMProject.description)
			})
		{
			NumberFields = new[] { typeof(PMProgressWorksheet.refNbr) };
			Line1Format = "{0:d}{1}{2}";
			Line1Fields = new[]
			{
				typeof(PMProgressWorksheet.date),
				typeof(PMProgressWorksheet.status),
				typeof(PMProgressWorksheet.projectID) };
			Line2Format = "{0}";
			Line2Fields = new[] { typeof(PMProgressWorksheet.description) };
			SelectForFastIndexing = typeof(Select2<PMProgressWorksheet,
				InnerJoin<PMProject, On<PMProgressWorksheet.projectID, Equal<PMProject.contractID>>>>);
			MatchWithJoin = typeof(InnerJoin<PMProject,
				On<PMProject.contractID, Equal<PMProgressWorksheet.projectID>>>);
		}
	}
}
