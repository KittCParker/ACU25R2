using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	[Flags]
	public enum ProjectFeatureSet : ushort
	{
		None = 0,
		ProjectAccounting = 1,
		ChangeOrders = 2,
		ChangeRequests = ChangeOrders | 4,
		Construction = 8,
		ProjectManagement = Construction | 16,
		Inventory = 32,
		ProjectSpecificInventory = Inventory | 64,
		Manufacturing = 128,
		Disabled = ushort.MaxValue
	}

	public static class FeatureSetHelper
	{
		private const string CurrentProjectFeatureSetSlotName = nameof(CurrentProjectFeatureSetSlotName);

		private static Dictionary<ProjectFeatureSet, Type> ProjectFeatureMapping = new Dictionary<ProjectFeatureSet, Type>
		{
			[ProjectFeatureSet.ProjectAccounting] = typeof(CS.FeaturesSet.projectAccounting),
			[ProjectFeatureSet.ChangeOrders] = typeof(CS.FeaturesSet.changeOrder),
			[ProjectFeatureSet.ChangeRequests] = typeof(CS.FeaturesSet.changeRequest),
			[ProjectFeatureSet.Construction] = typeof(CS.FeaturesSet.construction),
			[ProjectFeatureSet.ProjectManagement] = typeof(CS.FeaturesSet.constructionProjectManagement),
			[ProjectFeatureSet.Inventory] = typeof(CS.FeaturesSet.distributionModule),
			[ProjectFeatureSet.ProjectSpecificInventory] = typeof(CS.FeaturesSet.materialManagement),
			[ProjectFeatureSet.Manufacturing] = typeof(CS.FeaturesSet.manufacturing),
		};

		private static Dictionary<string, PXAccess.FeatureInfo> AllFeaturesInfo
			= PXAccess.GetAllFeaturesInfo().ToDictionary(x => x.ID.ToLower(), x => x);

		public static ProjectFeatureSet GetCurrentProjectFeatureSet()
		{
			ProjectFeatureSet? cachedValue = PXContext.GetSlot<ProjectFeatureSet?>(CurrentProjectFeatureSetSlotName);

			if (cachedValue != null && cachedValue.Value != ProjectFeatureSet.None)
				return cachedValue.Value;

			ProjectFeatureSet result = ProjectFeatureSet.None;

			foreach (var mapping in ProjectFeatureMapping)
				if (PXAccess.FeatureInstalled(mapping.Value.FullName))
					result |= mapping.Key;

			PXContext.SetSlot<ProjectFeatureSet?>(CurrentProjectFeatureSetSlotName, result);

			return result;
		}

		public static bool IsProjectFeatureDisabled(ProjectFeatureSet feature)
			=> !IsProjectFeatureEnabled(feature);

		public static bool IsProjectFeatureEnabled(ProjectFeatureSet feature)
			=> IsProjectFeatureIn(GetCurrentProjectFeatureSet(), feature);

		public static bool IsProjectFeatureIn(ProjectFeatureSet featureSet, ProjectFeatureSet feature)
			=> (featureSet & feature) == feature;

		public static IEnumerable<PXAccess.FeatureInfo> GetDisabledFeaturesInfo(ProjectFeatureSet featureSet)
		{
			foreach (var mapping in ProjectFeatureMapping)
				if (IsProjectFeatureIn(featureSet, mapping.Key) && !PXAccess.FeatureInstalled(mapping.Value.FullName))
					if (AllFeaturesInfo.TryGetValue(mapping.Value.FullName.ToLower(), out var info))
						yield return info;
		}
	}
}
