#nullable enable

namespace PX.Objects.CR.Extensions.CRCaseCommitments
{
	/// <summary>
	/// The class that represents a set of objects which are required to calculate case commitments.
	/// </summary>
	public class CaseCommitmentsDto
	{
		public CRCase Case { get; set; } = null!; // hack: wait for required
		public CR.CRCaseCommitments Commitments { get; set; } = null!; // hack: wait for required
		public CRCaseClass Class { get; set; } = null!; // hack: wait for required
		public CRActivityStatistics? ActivityStatistics { get; set; }
		public CRClassSeverityTime? SeverityTime { get; set; }
		public CRPMTimeActivity? FirstUnansweredActivity { get; set; }

		public CRCase? OriginalCase { get; set; }
		public CR.CRCaseCommitments? OriginalCommitments { get; set; }

		public void Deconstruct(out CRCase @case, out CR.CRCaseCommitments commitments, out CRCaseClass @class, out CRActivityStatistics? activityStatistics, out CRClassSeverityTime? targetConfigRecord, out CRPMTimeActivity? firstUnansweredActivity)
		{
			@case                   = Case;
			commitments             = Commitments;
			@class                  = Class;
			activityStatistics      = ActivityStatistics;
			targetConfigRecord      = SeverityTime;
			firstUnansweredActivity = FirstUnansweredActivity;
		}
	}
}
