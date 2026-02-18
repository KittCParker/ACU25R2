using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.EP;

namespace PX.Objects.CA
{
	public static class AddTrxFilterApprovalsHelper
	{
		public static bool IsApprovalRequired(PXGraph graph)
		{
			var isApprovalInstalled = PXAccess.FeatureInstalled<FeaturesSet.approvalWorkflow>();
			var areMapsAssigned = AssignedMapsExist(graph);
			return isApprovalInstalled && areMapsAssigned;
		}

		private static bool AssignedMapsExist(PXGraph graph)
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.approvalWorkflow>())
			{
				return false;
			}

			return SelectFrom<CASetupApproval>
				.InnerJoin<EPAssignmentMap>
					.On<CASetupApproval.assignmentMapID.IsEqual<EPAssignmentMap.assignmentMapID>>
				.Where<CASetupApproval.isActive.IsEqual<True>
					.And<EPAssignmentMap.entityType.IsEqual<AssignmentMapType.AssignmentMapTypeCashTransaction>>>.View.Select(graph).Any();
		}
	}
}
