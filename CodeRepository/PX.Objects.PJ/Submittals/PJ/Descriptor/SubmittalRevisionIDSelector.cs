using System;

using PX.Data;
using PX.Data.BQL;
using PX.Objects.PJ.Submittals.PJ.DAC;
using PX.Objects.PM;

namespace PX.Objects.PJ.Submittals.PJ.Descriptor
{
	public class SubmittalRevisionIDSelector: PXSelectorAttribute
	{
		public SubmittalRevisionIDSelector(Type submittalIDFieldType) : this(
			BqlTemplate
				.OfCommand<
					Search2<PJSubmittal.revisionID,
					InnerJoin<PMProject, On<PMProject.contractID, Equal<PJSubmittal.projectId>>>,
					Where<PJSubmittal.submittalID, Equal<Optional2<BqlPlaceholder.A>>,
						And<MatchUserFor<PMProject>>>,
					OrderBy<Asc<PJSubmittal.submittalID, Desc<PJSubmittal.revisionID>>>>>
				.Replace<BqlPlaceholder.A>(submittalIDFieldType)
				.ToType(),
			typeof(PJSubmittal.revisionID),
			typeof(PJSubmittal.summary))
		{
		}

		public SubmittalRevisionIDSelector(Type type, params Type[] fieldList)
			: base(type, fieldList)
		{
		}

		public SubmittalRevisionIDSelector(Type type, Type lookupJoin, bool cacheGlobal, Type[] fieldList)
			: base(type, lookupJoin, cacheGlobal, fieldList)
		{
		}
	}
}
