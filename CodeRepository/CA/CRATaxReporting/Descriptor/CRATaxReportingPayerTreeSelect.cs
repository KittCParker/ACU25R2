using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.Localizations.CA
{
	public class CRATaxReportingPayerTreeSelect : PXSelectOrganizationTree
	{
		public CRATaxReportingPayerTreeSelect(PXGraph graph) : base(graph)
		{
		}

		public CRATaxReportingPayerTreeSelect(PXGraph graph, Delegate handler) : base(graph, handler)
		{
		}

		public override IEnumerable tree([PXString] string AcctCD)
		{
			List<BranchItem> result = new List<BranchItem>();

			foreach (int? id in PXAccess.GetAvailableOrganizationIDs()
			.Where(id =>
				PXAccess.LocalizationEnabled<FeaturesSet.canadianLocalization>(
					PXAccess.GetOrganizationByID(id).OrganizationLocalizationCode)))
			{
				Organization org = Organization.PK.Find(_Graph, id);
				result.Add(new BranchItem
				{
					BAccountID = org.BAccountID,
					AcctCD = org.OrganizationCD,
					AcctName = org.OrganizationName,
					CanSelect = !(org.FileTaxesByBranches)
				});

				if (org.FileTaxesByBranches == true)
				{
					foreach (int branchId in PXAccess.GetChildBranchIDs(org.OrganizationID))
					{
						var branch = PXAccess.GetBranch(branchId);
						if (branch != null && branch.BAccountID != org.BAccountID)
						{
							result.Add(new BranchItem
							{
								BAccountID = branch.BAccountID,
								AcctCD = branch.BranchCD,
								AcctName = branch.BranchName,
								ParentBAccountID = org.BAccountID
							});
						}
					} 
				}
			}
				
			return result;
		}
	}
}
