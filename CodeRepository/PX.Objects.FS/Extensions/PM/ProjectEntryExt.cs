using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.FS;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.PM
{
	public class ProjectEntryExt : PXGraphExtension<ProjectEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();

		/// Overrides <seealso cref="ProjectEntry.ValidateProjectClosure(int?)"/>
		[PXOverride]
		public List<string> ValidateProjectClosure(int? projectID,
			Func<int?, List<string>> base_ValidateProjectClosure)
		{
			var errors = base_ValidateProjectClosure(projectID);

			var unprocessedServiceOrders = SelectFrom<FSServiceOrder>
				.Where<FSServiceOrder.projectID.IsEqual<P.AsInt>
					.And<FSServiceOrder.status.IsNotIn<ListField.ServiceOrderStatus.closed, ListField.ServiceOrderStatus.canceled>>>
				.View.Select(Base, projectID).FirstTableItems;
			errors.AddRange(unprocessedServiceOrders.Select(x =>
				PXMessages.LocalizeFormatNoPrefix(Messages.CannotCloseProjectUnprocessedServiceOrder, x.RefNbr)));

			var unprocessedAppointments = SelectFrom<FSAppointment>
				.Where<FSAppointment.projectID.IsEqual<P.AsInt>
					.And<FSAppointment.status.IsNotIn<ListField.AppointmentStatus.closed,
						ListField.AppointmentStatus.canceled, ListField.AppointmentStatus.billed>>>
				.View.Select(Base, projectID).FirstTableItems;
			errors.AddRange(unprocessedAppointments.Select(x =>
				PXMessages.LocalizeFormatNoPrefix(Messages.CannotCloseProjectUnprocessedAppointment, x.RefNbr)));

			var unprocessedServiceContracts = PXSelectReadonly<FSServiceContract,
				Where<FSServiceContract.projectID, Equal<Required<FSServiceContract.projectID>>,
					And<FSServiceContract.status, NotIn<Required<FSServiceContract.status>>>>>
				.Select(Base, projectID, new [] { ID.Status_ServiceContract.EXPIRED, ID.Status_ServiceContract.CANCELED })
				.RowCast<FSServiceContract>();
			errors.AddRange(unprocessedServiceContracts.Select(x =>
			{
				var message = x.RecordType == ID.RecordType_ServiceContract.ROUTE_SERVICE_CONTRACT
					? Messages.CannotCloseProjectUnprocessedRouteServiceContract
					: Messages.CannotCloseProjectUnprocessedServiceContract;

				return PXMessages.LocalizeFormatNoPrefix(message, x.RefNbr);
			}));

			return errors;
		}
	}
}
