using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.EP;
using System;
using System.Collections.Generic;

namespace PX.Objects.Extension
{
	/// <exclude/>
	public abstract class EPEmployeeDelegateExtension<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		#region State

		protected static bool IsExtensionActive() =>
			PXAccess.FeatureInstalled<FeaturesSet.expenseManagement>()
			|| PXAccess.FeatureInstalled<FeaturesSet.financialAdvanced>()
			|| PXAccess.FeatureInstalled<FeaturesSet.timeReportingModule>()
			|| PXAccess.FeatureInstalled<FeaturesSet.approvalWorkflow>();

		#endregion

		#region Selects

		public SelectFrom<
					EPWingman>
				.Where<
					EPWingman.employeeID.IsEqual<EPEmployee.bAccountID.FromCurrent>>
				.OrderBy<
					EPWingman.startsOn.Desc>
				.View Delegates;

		[PXHidden]
		public SelectFrom<
					EPWingman>
				.Where<
					EPWingman.delegationOf.IsEqual<EPDelegationOf.approvals>
					.And<EPWingman.employeeID.IsEqual<@P.AsInt>>>
				.View DelegatesForApprovals;

		#endregion

		#region Events

		public override void Initialize()
		{
			base.Initialize();

			List<string> values = new List<string>();
			List<string> labels = new List<string>();

			if (PXAccess.FeatureInstalled<FeaturesSet.approvalWorkflow>())
			{
				values.Add(EPDelegationOf.Approvals);
				labels.Add(EP.Messages.DelegationOfApprovals);
			}

			if (PXAccess.FeatureInstalled<FeaturesSet.expenseManagement>())
			{
				values.Add(EPDelegationOf.Expenses);
				labels.Add(EP.Messages.DelegationOfExpenses);
			}

			if (PXAccess.FeatureInstalled<FeaturesSet.financialAdvanced>() || PXAccess.FeatureInstalled<FeaturesSet.timeReportingModule>())
			{
				values.Add(EPDelegationOf.TimeEntries);
				labels.Add(EP.Messages.DelegationOfTimeEntries);
			}

			PXStringListAttribute.SetList<EPWingman.delegationOf>(Delegates.Cache, null, values.ToArray(), labels.ToArray());
		}

		protected virtual void _(Events.FieldUpdated<EPWingman, EPWingman.delegationOf> e)
		{
			if (e.NewValue?.IsIn(EPDelegationOf.Expenses, EPDelegationOf.TimeEntries) == true)
			{
				e.Row.StartsOn = null;
				e.Row.ExpiresOn = null;
			}
		}

		protected virtual void _(Events.RowPersisting<EPWingman> e)
		{
			if (e.Row == null) return;

			VerifyApprovalDelegateRow(e.Cache, e.Row);
		}

		protected virtual void _(Events.FieldVerifying<EPWingman, EPWingman.startsOn> e)
		{
			if (e.Row == null) return;

			if (e.NewValue == null)
			{
				throw new PXSetPropertyException(ErrorMessages.FieldIsEmpty);
			}

			// Acuminator disable once PX1047 RowChangesInEventHandlersForbiddenForArgs [Justification]
			e.Row.StartsOn = (DateTime)e.NewValue;

			VerifyStartsOnDateInThePast(e.Cache, e.Row);
		}

		protected virtual void _(Events.FieldDefaulting<EPWingman, EPWingman.startsOn> e)
		{
			if (e.Row == null) return;

			if (EPDelegationOf.Approvals.Equals(e.Row.DelegationOf) && e.NewValue == null)
			{
				e.NewValue = GetLastAllowedStartOnDate(e.Row);
				e.Cancel = true;
			}
		}

		#endregion

		#region Methods

		protected virtual void VerifyApprovalDelegateRow(PXCache cache, EPWingman row)
		{
			if (row.DelegationOf != EPDelegationOf.Approvals)
			{
				return;
			}

			VerifyStartsOnDateInThePast(cache, row);

			if (row.StartsOn != null && row.ExpiresOn != null && row.StartsOn > row.ExpiresOn)
			{
				cache.RaiseExceptionHandling<EPWingman.expiresOn>
					(row, row.ExpiresOn,
						new PXSetPropertyException(PX.Objects.EP.MessagesNoPrefix.DelegateExpiresOnDateBeforeStartsOn));
			}

			DateTime rowStartsOn = row.StartsOn.Value;
			DateTime rowExpiresOn = row.ExpiresOn.HasValue ? row.ExpiresOn.Value : DateTime.MaxValue;

			foreach (EPWingman item in DelegatesForApprovals.Select(row.EmployeeID))
			{
				if (item.RecordID == row.RecordID)
					continue;

				DateTime tStartA = item.StartsOn.Value;
				DateTime tEndA = item.ExpiresOn.HasValue ? item.ExpiresOn.Value : DateTime.MaxValue;

				if (
					tStartA <= rowExpiresOn && rowExpiresOn <= tEndA
					|| rowStartsOn <= tStartA && tEndA <= rowExpiresOn
					|| tStartA <= rowStartsOn && rowStartsOn <= tEndA
				)
				{
					if (
						row.ExpiresOn != null
						&& (
							tStartA <= rowExpiresOn && rowExpiresOn <= tEndA
							|| rowStartsOn <= tStartA && tEndA <= rowExpiresOn
						)
					)
					{
						cache.RaiseExceptionHandling<EPWingman.expiresOn>
							(row, row.ExpiresOn,
								new PXSetPropertyException(PX.Objects.EP.MessagesNoPrefix.DelegateStartsExpiresOnDatesInsideExistingPeriod));
					}

					if (
						tStartA <= rowStartsOn && rowStartsOn <= tEndA
						|| rowStartsOn <= tStartA && tEndA <= rowExpiresOn
					)
					{
						cache.RaiseExceptionHandling<EPWingman.startsOn>
							(row, row.StartsOn,
								new PXSetPropertyException(PX.Objects.EP.MessagesNoPrefix.DelegateStartsExpiresOnDatesInsideExistingPeriod));
					}
				}
			}
		}

		protected virtual void VerifyStartsOnDateInThePast(PXCache cache, EPWingman row)
		{
			if (row.StartsOn < PXTimeZoneInfo.Now.Date.AddMilliseconds(-1))
			{
				cache.RaiseExceptionHandling<EPWingman.startsOn>
					(row, row.StartsOn,
						new PXSetPropertyException(PX.Objects.EP.MessagesNoPrefix.DelegateStartsOnDateInThePast));
			}
		}

		protected virtual DateTime? GetLastAllowedStartOnDate(EPWingman row, DateTime? startsDate = null)
		{
			DateTime maxExpireOn = PXTimeZoneInfo.Now;
			foreach (EPWingman item in DelegatesForApprovals.Select(row.EmployeeID))
			{
				var dt = item.ExpiresOn ?? item.StartsOn;
				if (maxExpireOn < dt.Value)
				{
					maxExpireOn = dt.Value;
				}
			}
			return maxExpireOn.AddDays(1);
		}

		#endregion
	}
}
