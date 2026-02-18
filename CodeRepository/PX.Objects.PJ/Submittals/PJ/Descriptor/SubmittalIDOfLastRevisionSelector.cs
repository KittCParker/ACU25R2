using System;

using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.PJ.Submittals.PJ.DAC;
using PX.Objects.PM;

namespace PX.Objects.PJ.Submittals.PJ.Descriptor
{
	public class SubmittalIDOfLastRevisionSelector : PXSelectorAttribute
	{
		public SubmittalIDOfLastRevisionSelector(Type searchType = null)
			: this(
				searchType
				?? typeof(SelectFrom<PJSubmittal>
					.InnerJoin<PMProject>.On<PMProject.contractID.IsEqual<PJSubmittal.projectId>>
					.Where<PJSubmittal.isLastRevision.IsEqual<True>.And<MatchUserFor<PMProject>>>
					.SearchFor<PJSubmittal.submittalID>),
				typeof(PJSubmittal.submittalID),
				typeof(PJSubmittal.revisionID),
				typeof(PJSubmittal.summary))
		{
		}

		public SubmittalIDOfLastRevisionSelector(Type type, params Type[] fieldList)
			: base(type, fieldList)
		{
		}

		public SubmittalIDOfLastRevisionSelector(Type type, Type lookupJoin, bool cacheGlobal, Type[] fieldList)
			: base(type, lookupJoin, cacheGlobal, fieldList)
		{
		}
	}
}
