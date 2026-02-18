using System.Collections;
using System.Linq;
using PX.Objects.PJ.DailyFieldReports.PJ.GraphExtensions;
using PX.Common;
using PX.Data;
using PX.Objects.EP;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.Common.Descriptor;
using PX.Data.BQL;

namespace PX.Objects.PJ.DailyFieldReports.PJ.Descriptor.Attributes
{
    public class EmployeeExpenseSelectorAttribute : RelatedEntitiesBaseSelectorAttribute
    {
        public EmployeeExpenseSelectorAttribute()
            : base(typeof(EPExpenseClaimDetails.claimDetailCD),
                typeof(EPExpenseClaimDetails.claimDetailCD),
                typeof(EPExpenseClaimDetails.expenseDate),
                typeof(EPExpenseClaimDetails.expenseRefNbr),
                typeof(EPExpenseClaimDetails.employeeID),
                typeof(EPExpenseClaimDetails.branchID),
                typeof(EPExpenseClaimDetails.tranDesc),
                typeof(EPExpenseClaimDetails.curyTranAmtWithTaxes),
                typeof(EPExpenseClaimDetails.curyID),
                typeof(EPExpenseClaimDetails.status))
        {
        }

        public IEnumerable GetRecords()
        {
            var linkedEmployeeExpensesNumbers = _Graph.GetExtension<DailyFieldReportEntryEmployeeExpensesExtension>()
                .EmployeeExpenses.SelectMain().Select(ee => ee.EmployeeExpenseId);
            return GetRelatedEntities<EPExpenseClaimDetails, EPExpenseClaimDetails.contractID>()
                .Where(ec => ec.ClaimDetailCD.IsNotIn(linkedEmployeeExpensesNumbers));
        }

        public override void FieldVerifying(PXCache cache, PXFieldVerifyingEventArgs args)
		{
			if (args.NewValue == null || !ValidateValue || _BypassFieldVerifying.Value)
			{
				return;
			}

			bool isFound = SelectFrom<EPExpenseClaimDetails>
				.Where<EPExpenseClaimDetails.claimDetailCD.IsEqual<@P.AsString>>
				.View.Select(_Graph, args.NewValue.ToString()).Any();

			if (isFound)
			{
				return;
			}

			throw new PXSetPropertyException(SharedMessages.CannotBeFound, $"[{_FieldName}]");
		}
	}
}
