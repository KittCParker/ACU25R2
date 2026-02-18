using PX.Data;
using PX.Objects.CR.BQL.ActivityCalc;

namespace PX.Objects.CR
{
	/// <summary>
	/// The formulas that are used to calculate <see cref="CRActivityStatistics">activity statistics</see> for <see cref="CRSMEmail"/>.
	/// </summary>
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.incoming, Equal<True>,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastIncomingActivityNoteID, CRSMEmail.noteID>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.incoming, Equal<True>,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastIncomingActivityDate, CRSMEmail.completedDate>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastOutgoingActivityNoteID, CRSMEmail.noteID>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastOutgoingActivityDate, CRSMEmail.completedDate>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(FirstActivityCalc<CRActivityStatistics.initialOutgoingActivityCompletedAtDate, CRSMEmail.completedDate>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(FirstActivityCalc<CRActivityStatistics.initialOutgoingActivityCompletedAtNoteID, CRSMEmail.noteID>))]
	public sealed class CRSMEmailStatisticFormulas : PXAggregateAttribute { }

	/// <summary>
	/// The formulas that are used to calculate <see cref="CRActivityStatistics">activity statistics</see> for <see cref="CRActivity"/>.
	/// </summary>
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.incoming, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastIncomingActivityNoteID, CRActivity.noteID>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.incoming, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastIncomingActivityDate, CRActivity.completedDate>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastOutgoingActivityNoteID, CRActivity.noteID>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(LastActivityCalc<CRActivityStatistics.lastOutgoingActivityDate, CRActivity.completedDate>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(FirstActivityCalc<CRActivityStatistics.initialOutgoingActivityCompletedAtDate, CRActivity.completedDate>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.outgoing, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(FirstActivityCalc<CRActivityStatistics.initialOutgoingActivityCompletedAtNoteID, CRActivity.noteID>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.incoming, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(FirstActivityCalc<CRActivityStatistics.initialIncomingActivityNoteID, CRActivity.noteID>))]
	[PXUnboundFormula(typeof(Switch<Case<
		Where<CRActivity.incoming, Equal<True>,
			And<CRActivity.completedDate, IsNotNull,
			And<CRActivity.uistatus, Equal<ActivityStatusAttribute.completed>>>>, True>, False>), typeof(FirstActivityCalc<CRActivityStatistics.initialIncomingActivityDate, CRActivity.completedDate>))]
	public sealed class CRActivityStatisticFormulas : PXAggregateAttribute { }
}
