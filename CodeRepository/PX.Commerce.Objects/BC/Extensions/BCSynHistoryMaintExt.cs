using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PX.Commerce.Core;
using PX.Data;
using PX.Data.BQL.Fluent;

namespace PX.Commerce.Objects
{
	public class BCSynHistoryMaintExt : PXGraphExtension<BCSyncHistoryMaint>
	{
		public static bool IsActive() => CommerceFeaturesHelper.CommerceEdition;

		public SelectFrom<BCMatrixOptionsMapping>
		  .InnerJoin<BCSyncStatus>.On<BCSyncStatus.syncID.IsEqual<BCMatrixOptionsMapping.syncID>>
		  .Where<BCSyncStatus.status.IsNotEqual<BCSyncStatusAttribute.synchronized>>
		  .OrderBy<BCSyncStatus.externDescription.Asc, BCMatrixOptionsMapping.syncID.Asc, BCMatrixOptionsMapping.externalOptionName.Asc, BCMatrixOptionsMapping.externalOptionValue.Asc>
		  .View OptionMappings;
	}
}
