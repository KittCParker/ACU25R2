using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Objects.CS;
using PX.Objects.GL.DAC;

namespace PX.Objects.Portals
{
	#region SPBranchSelectorAttribute

	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false)]
	public sealed class SPBranchSelectorAttribute : PXCustomSelectorAttribute
	{
		private PXCache _cache;
		public Type OrgBAccountIDType;

		public SPBranchSelectorAttribute(Type orgBAccountIDType) : base(typeof(Search<GL.Branch.branchID>), new Type[] { typeof(GL.Branch.branchCD), typeof(GL.Branch.acctName) })
		{
			OrgBAccountIDType = orgBAccountIDType;
			Headers = new string[] { "Branch ID", "Description" };
			SubstituteKey = typeof(GL.Branch.branchCD);
			DescriptionField = typeof(GL.Branch.acctName);
		}
		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			_cache = sender;

			if (OrgBAccountIDType != null)
			{
				sender.Graph.FieldUpdated.AddHandler(BqlCommand.GetItemType(OrgBAccountIDType), OrgBAccountIDType.Name, OrgBAccountFieldUpdated);
				sender.Graph.RowSelected.AddHandler(BqlCommand.GetItemType(OrgBAccountIDType), OrgBAccountRowSelected);
			}
		}

		private void OrgBAccountFieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
		{
			int? orgBAccountID = (int?)cache.GetValue(e.Row, OrgBAccountIDType.Name);
			HashSet<int> branchIDs = PXAccess.GetBranchIDsByBAccountID(orgBAccountID);
			if (branchIDs.Count > 0)
			{
				int? fieldValue = (int?)cache.GetValue(e.Row, _FieldName);
				if (fieldValue.HasValue && branchIDs.Contains(fieldValue.Value))
				{
					//do nothing
				}
				else if (branchIDs.Count == 1)
				{
					cache.SetValueExt(e.Row, _FieldName, branchIDs.First());
				}
				else
				{
					cache.SetValueExt(e.Row, _FieldName, null);
				}
			}
			else
			{
				cache.SetValueExt(e.Row, _FieldName, null);
			}
		}

		private void OrgBAccountRowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			bool enableBranchSelector = true;

			int? orgBAccountID = (int?)sender.GetValue(e.Row, OrgBAccountIDType.Name);
			if (orgBAccountID.HasValue)
			{
				var branch = PXAccess.GetBranchByBAccountID(orgBAccountID);
				if (branch != null)
				{
					enableBranchSelector = false;
				}
				else {
					var organization = PXAccess.GetOrganizationByBAccountID(orgBAccountID);
					if (organization != null)
					{
						enableBranchSelector = !organization.IsSingle;
					}
				}
			}

			if (!PXAccess.FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>())
			{
				enableBranchSelector = false;
			}

			PXUIFieldAttribute.SetEnabled(sender, _FieldName, enableBranchSelector);
		}

		public IEnumerable GetRecords()
		{
			int? orgBAccountID = _cache.GetValue(_cache.Current, OrgBAccountIDType.Name) as int?;
			HashSet<int> branchIDs = PXAccess.GetBranchIDsByBAccountID(orgBAccountID);

			foreach (PXResult<GL.Branch, Organization> res in PXSelectJoin<GL.Branch,
																InnerJoin<Organization, On<Organization.organizationID, Equal<GL.Branch.organizationID>>>,
																Where<GL.Branch.branchID, In<Required<GL.Branch.branchID>>>>.Select(_Graph, branchIDs))
			{
				GL.Branch entry = res;
				yield return entry;
			}
		}
	}

	#endregion
}
