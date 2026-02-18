using System.Web.Caching;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Extensions;
using PX.Objects.CR.Standalone;

namespace PX.Objects.PM
{
	public class PMProjectManagerAttribute : PXAggregateAttribute, IPXFieldVerifyingSubscriber
	{
		public PMProjectManagerAttribute()
		{
			_Attributes.Add(new PXDimensionSelectorAttribute(
				"EMPLOYEE",
				typeof(Search<EPEmployee.bAccountID>),
				typeof(EPEmployee.acctCD),
				typeof(EPEmployee.bAccountID),
				typeof(EPEmployee.acctCD),
				typeof(EPEmployee.acctName),
				typeof(EPEmployee.departmentID))
			{
				DescriptionField = typeof(EPEmployee.acctName)
			});

			_Attributes.Add(new PXRestrictorAttribute(
				typeof(Where<EPEmployee.vStatus.IsEqual<AP.VendorStatus.active>>),
				EP.Messages.InactiveEpmloyee,
				typeof(EPEmployee.acctCD),
				typeof(EPEmployee.vStatus)));
		}

		public void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (e.Row == null || e.NewValue == null)
			{
				return;
			}

			var employee =
				new SelectFrom<EPEmployee>.Where<EPEmployee.acctCD.IsEqual<@P.AsString>>.
					View(sender.Graph).SelectSingle(e.NewValue);
			if (employee == null)
			{
				return;
			}

			if (employee.VStatus != AP.VendorStatus.Active)
			{
				e.Cancel = true;
				sender.RaiseExceptionHandling(_FieldName, e.Row, e.NewValue,
					new PXSetPropertyException(e.Row as IBqlTable, EP.Messages.InactiveEpmloyee, typeof(EPEmployee.acctCD),
						typeof(EPEmployee.vStatus)));
			}
		}
	}
}
