using System;
using System.Collections;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Common;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.GL;
using PX.Objects.EP;
using PX.Objects.FS.Interfaces;
using System.Linq;
using System.Collections.Generic;
using PX.Objects.AP;
using PX.Objects.Common;
using PX.Objects.PM;
using System.Text.RegularExpressions;
using System.Globalization;

// ReSharper disable InconsistentNaming

namespace PX.Objects.FS
{
	using AccessRightsCheckClause = Match</*Customer, */Current<AccessInfo.userName>>;

	using VendorSelectBase = SelectFrom<Vendor>
		.LeftJoin<EPEmployee>.On<Vendor.bAccountID.IsEqual<EPEmployee.bAccountID>>
		.LeftJoin<FSEmployeeSkill>.On<FSEmployeeSkill.employeeID.IsEqual<Vendor.bAccountID>>
		.LeftJoin<SchedulerEmployeeSkill>.On<SchedulerEmployeeSkill.skillID.IsEqual<FSEmployeeSkill.skillID>>
		.LeftJoin<FSLicense>.On<FSLicense.employeeID.IsEqual<Vendor.bAccountID>>
		.LeftJoin<SchedulerEmployeeLicenseType>.On<SchedulerEmployeeLicenseType.licenseTypeID.IsEqual<FSLicense.licenseTypeID>>
		.LeftJoin<FSGeoZoneEmp>.On<FSGeoZoneEmp.employeeID.IsEqual<Vendor.bAccountID>>
		.LeftJoin<SchedulerEmployeeGeoZone>.On<SchedulerEmployeeGeoZone.geoZoneID.IsEqual<FSGeoZoneEmp.geoZoneID>>
		.LeftJoin<BranchAlias>.On<BranchAlias.bAccountID.IsEqual<Vendor.parentBAccountID>>;

	using AppointmentEmployeeSelectBase = SelectFrom<Vendor>
		.InnerJoin<SchedulerAppointmentEmployee>.On<SchedulerAppointmentEmployee.employeeID.IsEqual<Vendor.bAccountID>>
		.InnerJoin<SchedulerAppointment>.On<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentEmployee.appointmentID>>
		.InnerJoin<SchedulerServiceOrder>.On<SchedulerServiceOrder.sOID.IsEqual<SchedulerAppointment.sOID>>
		.LeftJoin<FSAppointmentDet>.On<FSAppointmentDet.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
		.LeftJoin<InventoryItem>.On<InventoryItem.inventoryID.IsEqual<FSAppointmentDet.inventoryID>>
		.LeftJoin<FSGeoZonePostalCode>.On<FSGeoZonePostalCode.postalCode.IsEqual<SchedulerServiceOrder.postalCode>>
		.LeftJoin<FSGeoZone>.On<FSGeoZone.geoZoneID.IsEqual<FSGeoZonePostalCode.geoZoneID>>
		.LeftJoin<FSServiceLicenseType>.On<FSServiceLicenseType.serviceID.IsEqual<FSAppointmentDet.inventoryID>>
		.LeftJoin<FSLicenseType>.On<FSLicenseType.licenseTypeID.IsEqual<FSServiceLicenseType.licenseTypeID>>
		.LeftJoin<FSServiceSkill>.On<FSServiceSkill.serviceID.IsEqual<FSAppointmentDet.inventoryID>>
		.LeftJoin<FSSkill>.On<FSSkill.skillID.IsEqual<FSServiceSkill.skillID>>;

	using AppointmentsNoEmployeesSelectBase = SelectFrom<SchedulerAppointment>
		.LeftJoin<SchedulerAppointmentEmployee>.On<SchedulerAppointmentEmployee.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
		.InnerJoin<SchedulerServiceOrder>.On<SchedulerServiceOrder.sOID.IsEqual<SchedulerAppointment.sOID>>
		.LeftJoin<FSAppointmentDet>.On<FSAppointmentDet.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
		.LeftJoin<InventoryItem>.On<InventoryItem.inventoryID.IsEqual<FSAppointmentDet.inventoryID>>
		.LeftJoin<FSGeoZonePostalCode>.On<FSGeoZonePostalCode.postalCode.IsEqual<SchedulerServiceOrder.postalCode>>
		.LeftJoin<FSGeoZone>.On<FSGeoZone.geoZoneID.IsEqual<FSGeoZonePostalCode.geoZoneID>>
		.LeftJoin<FSServiceLicenseType>.On<FSServiceLicenseType.serviceID.IsEqual<FSAppointmentDet.inventoryID>>
		.LeftJoin<FSLicenseType>.On<FSLicenseType.licenseTypeID.IsEqual<FSServiceLicenseType.licenseTypeID>>
		.LeftJoin<FSServiceSkill>.On<FSServiceSkill.serviceID.IsEqual<FSAppointmentDet.inventoryID>>
		.LeftJoin<FSSkill>.On<FSSkill.skillID.IsEqual<FSServiceSkill.skillID>>;

	using ServiceOrdersBase = SelectFrom<SchedulerServiceOrder>
		.InnerJoin<FSSODet>.On<FSSODet.sOID.IsEqual<SchedulerServiceOrder.sOID>>
		.LeftJoin<InventoryItem>.On<InventoryItem.inventoryID.IsEqual<FSSODet.inventoryID>>
		.LeftJoin<INItemClass>.On<INItemClass.itemClassID.IsEqual<InventoryItem.itemClassID>>;

	using SearchAppointmentsBase = SelectFrom<SchedulerAppointment>
		.InnerJoin<SchedulerServiceOrder>.On<SchedulerServiceOrder.sOID.IsEqual<SchedulerAppointment.sOID>>;

	internal static class SchedulerFilterSelector
	{
		public static PXFilterRow[] ForDACs(this PXView.PXFilterRowCollection filters, string[] dacNames, bool includeMainDAC = false)
		{
			return AccountForDACs(filters, dacNames, includeMainDAC);
		}
		public static PXFilterRow[] ForDACs(this PXFilterRow[] filters, string[] dacNames, bool includeMainDAC = false)
		{
			return AccountForDACs(filters, dacNames, includeMainDAC);
		}

		public static PXFilterRow[] ExceptForDACs(this PXFilterRow[] filters, string[] dacNames, bool exceptMainDAC = false)
		{
			return AccountForDACs(filters, dacNames, exceptMainDAC, false);
		}

		private static PXFilterRow[] AccountForDACs(PXFilterRow[] filters, string[] dacNames, bool accountForMainDAC = false, bool shouldInclude = true)
		{
			var result = filters.Where(x =>
			{
				foreach (var dac in dacNames)
				{
					if (x.DataField.StartsWith($"{dac}__")) return shouldInclude;
				}
				if (!x.DataField.Contains("__") && accountForMainDAC) return shouldInclude;
				return !shouldInclude;
			}).ToArray();
			return result;
		}
	}

	public partial class SchedulerMaint : PXGraph<SchedulerMaint>
	{
		private const int MAXIMUM_ROWS = 2000;

		[InjectDependency]
		private ISchedulerDataHandler _dataHandler { get; set; }

		[PXHidden]
		public SelectFrom<BAccount>.View BAccounts; // Not used directly -- needed here to load the descendants (employees, customers etc)
		[PXHidden]
		public SelectFrom<BAccountR>.View BAccountsR;

		[PXHidden]
		public SelectFrom<Branch>.View Branches; // Not used directly -- needed for loading priority

		[PXHidden]
		public SelectFrom<BranchAlias>.View BranchAliases; // Not used directly -- needed for loading priority

		public SelectFrom<FSServiceOrder>.View AllServiceOrders;
		public SelectFrom<FSAppointment>.View AllAppointments;
		public SelectFrom<Location>.View AllLocations;
		public SelectFrom<Contact>.View AllContacts;
		public SelectFrom<FSRoom>.View AllRooms;
		public SelectFrom<FSServiceContract>.View AllContracts;
		public SelectFrom<InventoryItem>.View InventoryItems;
		public SelectFrom<FSSetup>.View Setup;

		// TODO: Add check where needed: (see ExternalControls)
		//BAccount.type, NotEqual<BAccountType.prospectType>,

		#region Filters
		[PXHidden]
		public PXFilter<SchedulerDatesFilter> DatesFilter;

		protected virtual IEnumerable datesFilter()
		{
			if (DatesFilter.Current?.PeriodKind == null)
			{
				DatesFilter.Current = _dataHandler.LoadDatesFilter(PXContext.GetScreenID());
				DatesFilter.Cache.SetStatus(DatesFilter.Current, PXEntryStatus.Notchanged); // Pushing into Cache
			}
			return new SchedulerDatesFilter[] { DatesFilter.Current };
		}

		protected virtual void _(Events.RowUpdated<SchedulerDatesFilter> e)
		{
			// TODO: Workaround for the time-zone issue introduced in the fix of AC-295418,AC-295424 (PR#66542)
			DatesFilter.Current.DateBegin = DatesFilter.Current.DateBegin?.ToUniversalTime();
			DatesFilter.Current.DateEnd = DatesFilter.Current.DateEnd?.ToUniversalTime();
		}

		[PXHidden]
		public PXFilter<SchedulerInitData> InitData;

		protected virtual void _(Events.RowInserted<SchedulerInitData> e)
		{
			InitData.Current.MapAPIKey = SharedFunctions.GetMapApiKey(this);
			InitData.Current.EnableGPSTracking = SharedFunctions.IsGPSTrackingEnabled(this);
			InitData.Current.GPSRefreshTrackingTime = SharedFunctions.GetGPSRefreshTrackingTime(this);
		}


		[PXHidden]
		public PXFilter<SchedulerSOFilter> SOFilter;

		[PXHidden]
		public PXFilter<LastUpdatedAppointmentFilter> LastUpdatedAppointmentFilter;

		public PXFilter<SchedulerAppointmentFilter> AppointmentFilter;

		public PXFilter<SchedulerDevicesFilter> DevicesFilter;
		#endregion

		#region Service Order
		// TODO: Some details may not fit in the pageSize window, that could result in the last(?) SO not displayed correctly
		// => make a delegate that would strip the last SO if it's not a full read
		// Also make sure that the rest(preceding) of the SOs are fetched correctly
		[PXFilterable]
		public ServiceOrdersBase
			.LeftJoin<FSServiceLicenseType>.On<FSServiceLicenseType.serviceID.IsEqual<FSSODet.inventoryID>>
			.LeftJoin<FSServiceSkill>.On<FSServiceSkill.serviceID.IsEqual<FSSODet.inventoryID>>
			.LeftJoin<FSSOEmployee>.On<FSSOEmployee.sOID.IsEqual<SchedulerServiceOrder.sOID>>
			.View.ReadOnly ServiceOrders;

		[PXHidden]
		public ServiceOrdersBase
			.Where<FSSODet.lineType.IsEqual<ListField_LineType_UnifyTabs.Service>
				.And<FSSODet.status.IsNotEqual<FSSODet.status.Completed>>
				.And<FSSODet.status.IsNotEqual<FSSODet.status.Canceled>>
				.And<SchedulerServiceOrder.quote.IsEqual<False>>
				.And<SchedulerServiceOrder.hold.IsEqual<False>>
				.And<SchedulerServiceOrder.closed.IsEqual<False>>
				.And<SchedulerServiceOrder.canceled.IsEqual<False>>
				.And<SchedulerServiceOrder.completed.IsEqual<False>>
				.And<SchedulerServiceOrder.appointmentsNeeded.IsEqual<True>>
				.And<Where<Exists<SelectFrom<FSSODetAlias>
					.Where<FSSODetAlias.sOID.IsEqual<SchedulerServiceOrder.sOID>
						.And<FSSODetAlias.status.IsEqual<FSSODet.status.ScheduleNeeded>>
						.And<FSSODetAlias.lineType.IsEqual<ListField_LineType_UnifyTabs.Service>>>>>>>
			.View.ReadOnly ServiceOrdersDelegateQuery;

		protected virtual IEnumerable serviceOrders()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			// Select InventoryItem if either FSLicenseType or FSSkill is set
			(int startRow, int totalRows) = (0, 0);
			var command = ServiceOrdersDelegateQuery.View.BqlSelect;
			var parameters = new object[] { };
			PXFilterRow[] filters = PXView.Filters;

			var serviceFilters = filters.ForDACs(new string[] { nameof(FSServiceLicenseType), nameof(FSServiceSkill), nameof(FSLicenseType), nameof(FSSkill) });
			if (serviceFilters.Length > 0)
			{
				var servicesSelect = new SelectFrom<InventoryItem>
					.LeftJoin<FSServiceLicenseType>.On<FSServiceLicenseType.serviceID.IsEqual<InventoryItem.inventoryID>>
					.LeftJoin<FSLicenseType>.On<FSLicenseType.licenseTypeID.IsEqual<FSServiceLicenseType.licenseTypeID>>
					.LeftJoin<FSServiceSkill>.On<FSServiceSkill.serviceID.IsEqual<InventoryItem.inventoryID>>
					.LeftJoin<FSSkill>.On<FSSkill.skillID.IsEqual<FSServiceSkill.skillID>>
					.View.ReadOnly(this);

				var services = servicesSelect.View.Select(PXView.Currents, null, null,
					null, null, serviceFilters, ref startRow, PXView.MaximumRows, ref totalRows).RowCast<InventoryItem>();
				parameters = parameters.Append(new[] { services.Select(obj => (object)obj.InventoryID).ToArray() });
				command = command.WhereAnd<Where<FSSODet.inventoryID.IsIn<@P.AsInt>>>();
			}

			var employeeFilters = filters.ForDACs(new string[] { nameof(FSSOEmployee), nameof(EPEmployee), nameof(Vendor), nameof(FSGeoZone), nameof(BranchAlias) });
			if (employeeFilters.Length > 0)
			{
				var employeeSelect = new SelectFrom<FSSOEmployee>
					.InnerJoin<Vendor>.On<Vendor.bAccountID.IsEqual<FSSOEmployee.employeeID>>
					.LeftJoin<EPEmployee>.On<EPEmployee.bAccountID.IsEqual<FSSOEmployee.employeeID>>
					.LeftJoin<FSGeoZoneEmp>.On<FSGeoZoneEmp.employeeID.IsEqual<EPEmployee.bAccountID>>
					.LeftJoin<FSGeoZone>.On<FSGeoZone.geoZoneID.IsEqual<FSGeoZoneEmp.geoZoneID>>
					.LeftJoin<BranchAlias>.On<BranchAlias.bAccountID.IsEqual<EPEmployee.parentBAccountID>>
					.View.ReadOnly(this);

				var employees = employeeSelect.View.Select(PXView.Currents, null, null,
					null, null, employeeFilters, ref startRow, PXView.MaximumRows, ref totalRows).RowCast<FSSOEmployee>();
				parameters = parameters.Append(new[] { employees.Select(obj => (object)obj.EmployeeID).ToArray() });
				command = command.WhereAnd<Where<
					Exists<SelectFrom<FSSOEmployee>
						.Where<FSSOEmployee.employeeID.IsIn<@P.AsInt>
						.And<FSSOEmployee.sOID.IsEqual<SchedulerServiceOrder.sOID>>>>>>();
			}

			var view = new PXView(this, true, command);
			(startRow, totalRows) = (PXView.StartRow, 0);
			var mainFilters = filters.ExceptForDACs(new string[] {
				nameof(FSServiceLicenseType), nameof(FSServiceSkill), nameof(FSLicenseType), nameof(FSSkill), nameof(FSSOEmployee), nameof(EPEmployee), nameof(Vendor), nameof(FSGeoZone), nameof(BranchAlias) });
			using (new PXFieldScope(view, GetSOFieldScopeFields()))
			{
				var serviceOrderEntries = view.Select(PXView.Currents, parameters, PXView.Searches, PXView.SortColumns, PXView.Descendings,
					mainFilters, ref startRow, PXView.MaximumRows, ref totalRows);
				delegateResult.AddRange(serviceOrderEntries);
			}

			return delegateResult;
		}

		public SelectFrom<Vendor>
			.InnerJoin<Contact>.On<Contact.contactID.IsEqual<Vendor.defContactID>>
			.InnerJoin<FSSOEmployee>.On<FSSOEmployee.employeeID.IsEqual<Vendor.bAccountID>>
			.Where<FSSOEmployee.sOID.IsEqual<SchedulerSOFilter.sOID.FromCurrent>>
			.View.ReadOnly SelectedSOEmployees;
		#endregion

		#region SearchAppointments
		[PXFilterable]
		public SearchAppointmentsBase
			.LeftJoin<FSAppointmentDet>.On<FSAppointmentDet.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
			.LeftJoin<InventoryItem>.On<InventoryItem.inventoryID.IsEqual<FSAppointmentDet.inventoryID>>
			.LeftJoin<FSServiceLicenseType>.On<FSServiceLicenseType.serviceID.IsEqual<FSAppointmentDet.inventoryID>>
			.LeftJoin<FSServiceSkill>.On<FSServiceSkill.serviceID.IsEqual<FSAppointmentDet.inventoryID>>
			.LeftJoin<SchedulerAppointmentEmployee>.On<SchedulerAppointmentEmployee.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
			.LeftJoin<Vendor>.On<Vendor.bAccountID.IsEqual<SchedulerAppointmentEmployee.employeeID>>
			.LeftJoin<EPEmployee>.On<EPEmployee.bAccountID.IsEqual<SchedulerAppointmentEmployee.employeeID>>
			.LeftJoin<BranchAlias>.On<BranchAlias.bAccountID.IsEqual<EPEmployee.parentBAccountID>>
			.View.ReadOnly SearchAppointments;

		[PXHidden]
		public SearchAppointmentsBase
			.LeftJoin<FSAppointmentDet>.On<FSAppointmentDet.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
			.LeftJoin<InventoryItem>.On<InventoryItem.inventoryID.IsEqual<FSAppointmentDet.inventoryID>>
			.LeftJoin<FSGeoZonePostalCode>.On<FSGeoZonePostalCode.postalCode.IsEqual<SchedulerServiceOrder.postalCode>>
			.LeftJoin<FSGeoZone>.On<FSGeoZone.geoZoneID.IsEqual<FSGeoZonePostalCode.geoZoneID>>
			.AggregateTo<GroupBy<SchedulerAppointment.appointmentID>>
			.View.ReadOnly SearchAppointmentsBaseDelegate;

		protected virtual IEnumerable searchAppointments()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			(int startRow, int totalRows) = (0, 0);
			var command = SearchAppointmentsBaseDelegate.View.BqlSelect;
			var parameters = new object[] { };
			PXFilterRow[] filters = PXView.Filters;

			var serviceFilters = filters.ForDACs(new string[] { nameof(FSServiceLicenseType), nameof(FSServiceSkill), nameof(FSLicenseType), nameof(FSSkill) });
			if (serviceFilters.Length > 0)
			{
				var servicesSelect = new SelectFrom<InventoryItem>
					.LeftJoin<FSServiceLicenseType>.On<FSServiceLicenseType.serviceID.IsEqual<InventoryItem.inventoryID>>
					.LeftJoin<FSLicenseType>.On<FSLicenseType.licenseTypeID.IsEqual<FSServiceLicenseType.licenseTypeID>>
					.LeftJoin<FSServiceSkill>.On<FSServiceSkill.serviceID.IsEqual<InventoryItem.inventoryID>>
					.LeftJoin<FSSkill>.On<FSSkill.skillID.IsEqual<FSServiceSkill.skillID>>
					.View.ReadOnly(this);

				var services = servicesSelect.View.Select(PXView.Currents, null, null,
					null, null, serviceFilters, ref startRow, PXView.MaximumRows, ref totalRows).RowCast<InventoryItem>();
				parameters = parameters.Append(new[] { services.Select(obj => (object)obj.InventoryID).ToArray() });
				command = command.WhereAnd<Where<FSAppointmentDet.inventoryID.IsIn<@P.AsInt>>>();
			}

			var employeeFilters = filters.ForDACs(new string[] { nameof(Vendor), nameof(EPEmployee), nameof(BranchAlias) });
			if (employeeFilters.Length > 0)
			{
				var employeeSelect = new SelectFrom<BAccount>
					.InnerJoin<Vendor>.On<Vendor.bAccountID.IsEqual<BAccount.bAccountID>>
					.LeftJoin<EPEmployee>.On<EPEmployee.bAccountID.IsEqual<BAccount.bAccountID>>
					.LeftJoin<BranchAlias>.On<BranchAlias.bAccountID.IsEqual<EPEmployee.parentBAccountID>>
					.Where<Vendor.vStatus.IsNotEqual<VendorStatus.inactive>
						.And<FSxEPEmployee.sDEnabled.IsEqual<True>
							.Or<FSxVendor.sDEnabled.IsEqual<True>>>>
					.View.ReadOnly(this);
				var employees = employeeSelect.View.Select(PXView.Currents, null, null,
					null, null, employeeFilters, ref startRow, MAXIMUM_ROWS, ref totalRows).RowCast<Vendor>();
				parameters = parameters.Append(new[] { employees.Select(obj => (object)obj.BAccountID).ToArray() });
				command = command.WhereAnd<Where<
					Exists<SelectFrom<SchedulerAppointmentEmployee>
						.Where<SchedulerAppointmentEmployee.employeeID.IsIn<@P.AsInt>
						.And<SchedulerAppointmentEmployee.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>>>>>();
			}

			int keysNum = SearchAppointmentsBaseDelegate.Cache.Keys.Count;

			// Sort by <recent first> by default
			var sorts = PXView.SortColumns;
			var descs = PXView.Descendings;
			var count = sorts.Length - 2;
			sorts = sorts.Take(count).ToArray().Append("CreatedDateTime");
			descs = descs.Take(count).ToArray().Append(true);

			var view = new PXView(this, true, command);
			(startRow, totalRows) = (PXView.StartRow, 0);
			var mainFilters = filters.ExceptForDACs(new string[] { nameof(Vendor), nameof(EPEmployee), nameof(BranchAlias) });
			using (new PXFieldScope(view, GetAppointmentFieldScopeFields()))
			{
				var searchResults = view.Select(PXView.Currents, parameters, PXView.Searches, sorts, descs,
					mainFilters, ref startRow, PXView.MaximumRows, ref totalRows);
				delegateResult.AddRange(searchResults);
			}

			return delegateResult;
		}
		#endregion

		#region HighlightedSearchAppointment
		[PXHidden]
		public SelectFrom<SchedulerAppointment>
			.Where<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.searchAppointmentID.FromCurrent>>
			.View.ReadOnly HighlightedSearchAppointment;
		#endregion

		#region Selected Appointment and related Views
		public SelectFrom<SchedulerAppointment>
			.Where<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.appointmentID.FromCurrent>>
			.View.ReadOnly SelectedAppointment;

		protected virtual IEnumerable selectedAppointment()
		{
			var view = new PXView(this, true, SelectedAppointment.View.BqlSelect);
			var appointment = view.SelectSingle() as SchedulerAppointment;
			if (appointment == null) return new SchedulerAppointment[] { null };

			// Store the last used service order type in a FSAppointment object for it to be accessible by EditScreen
			var storedAppointment = new FSAppointment()
			{
				SrvOrdType = appointment.SrvOrdType,
				RefNbr = appointment.RefNbr,
			};
			AllAppointments.Current = storedAppointment;

			return new SchedulerAppointment[] { appointment };
		}

		public SelectFrom<SchedulerServiceOrder>
			.Where<SchedulerServiceOrder.sOID.IsEqual<SchedulerSOFilter.sOID.FromCurrent>
				.And<AccessRightsCheckClause>>
			.View.ReadOnly SelectedSO;

		protected virtual IEnumerable selectedSO()
		{
			var view = new PXView(this, true, SelectedSO.View.BqlSelect);
			var serviceOrder = view.SelectSingle() as SchedulerServiceOrder;
			if (serviceOrder == null) return new SchedulerServiceOrder[] { null };

			// Store the last used service order type in a FSServiceOrder object for it to be accessible by EditScreen
			var storedServiceOrder = new FSServiceOrder()
			{
				SrvOrdType = serviceOrder.SrvOrdType,
				RefNbr = serviceOrder.RefNbr,
			};
			AllServiceOrders.Current = storedServiceOrder;

			return new SchedulerServiceOrder[] { serviceOrder };
		}

		public SelectFrom<Vendor>
			.LeftJoin<EPEmployee>.On<EPEmployee.bAccountID.IsEqual<Vendor.bAccountID>>
			.InnerJoin<Contact>.On<Contact.contactID.IsEqual<Vendor.defContactID>>
			.InnerJoin<SchedulerAppointmentEmployee>.On<SchedulerAppointmentEmployee.employeeID.IsEqual<Vendor.bAccountID>>
			.Where<SchedulerAppointmentEmployee.appointmentID.IsEqual<SchedulerAppointmentFilter.appointmentID.FromCurrent>>
			.View.ReadOnly SelectedAppointmentEmployees;
		#endregion

		#region LastUpdatedAppointment
		public AppointmentEmployeeSelectBase
			.Where<SchedulerAppointment.appointmentID.IsEqual<LastUpdatedAppointmentFilter.appointmentID.FromCurrent>>
			.View.ReadOnly LastUpdatedAppointment;

		[PXHidden]
		public SearchAppointmentsBase
			.LeftJoin<SchedulerAppointmentEmployee>.On<SchedulerAppointmentEmployee.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
			.LeftJoin<Vendor>.On<Vendor.bAccountID.IsEqual<SchedulerAppointmentEmployee.employeeID>>
			.LeftJoin<EPEmployee>.On<EPEmployee.bAccountID.IsEqual<SchedulerAppointmentEmployee.employeeID>>
			.Where<SchedulerAppointment.appointmentID.IsEqual<LastUpdatedAppointmentFilter.appointmentID.FromCurrent>>
			.View.ReadOnly LastUpdatedAppointment_Reversed;

		protected virtual IEnumerable lastUpdatedAppointment()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			(int startRow, int totalRows) = (0, 0);
			var appointmentEntries = LastUpdatedAppointment_Reversed.View.Select(PXView.Currents, PXView.Parameters, PXView.Searches,
				PXView.SortColumns, PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows);

			foreach (PXResult<SchedulerAppointment, SchedulerServiceOrder, SchedulerAppointmentEmployee, Vendor, EPEmployee> it in appointmentEntries)
			{
				delegateResult.Add(new PXResult<Vendor, EPEmployee, SchedulerAppointmentEmployee, SchedulerAppointment, SchedulerServiceOrder>(
					it ?? new Vendor(), it ?? new EPEmployee(), it ?? new SchedulerAppointmentEmployee(), it, it));
			}

			return delegateResult;
		}

		#endregion

		#region SuitableEmployees

		public SelectFrom<SchedulerSuitableEmployee>.View.ReadOnly SuitableEmployees;

		protected virtual IEnumerable suitableEmployees()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			var filter = AppointmentFilter.SelectSingle();
			var mainFilter = MainAppointmentFilter.SelectSingle();
			var setup = Setup.SelectSingle();
			var hasAssignableSO = (filter.AssignableSOID ?? 0) != 0;
			var hasAssignableSODet = (filter.AssignableSODetID ?? 0) != 0;
			var hasAssignableAppointment = (filter.AssignableAppointmentID ?? 0) != 0;

			var allStaff = GetStaff(null, new PXFilterRow[] { }).ToHashSet(new VendorComparer());

			if (allStaff.Count == 0)
			{
				return delegateResult;
			}

			var allStaffIds = allStaff.Select(x => x.BAccountID).ToHashSet();
			
			delegateResult.AddRange(allStaff.Select(staff => new SchedulerSuitableEmployee() {
				BAccountID = staff.BAccountID,
				Type = staff.Type
			}));

			if (!hasAssignableSO && !hasAssignableAppointment) return delegateResult;

			// Check default employees
			var defaultEmployeesView = hasAssignableSO
				? new SelectFrom<FSSOEmployee>
					.Where<FSSOEmployee.sOID.IsEqual<SchedulerAppointmentFilter.assignableSOID.FromCurrent>>
					.View(this).View
				: new SelectFrom<FSSOEmployee>
					.InnerJoin<SchedulerAppointment>.On<SchedulerAppointment.sOID.IsEqual<FSSOEmployee.sOID>>
					.Where<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.assignableAppointmentID.FromCurrent>>
					.View(this).View;

			var defaultEmployees = defaultEmployeesView.BqlSelect.Select<FSSOEmployee>(this, null)
				.Select(x => x.EmployeeID).ToHashSet();

			// Check project
			var projectView = hasAssignableSO
				? new SelectFrom<PMProject>
					.InnerJoin<SchedulerServiceOrder>.On<SchedulerServiceOrder.projectID.IsEqual<PMProject.contractID>
						.And<SchedulerServiceOrder.sOID.IsEqual<SchedulerAppointmentFilter.assignableSOID.FromCurrent>>>
					.View(this).View
				: new SelectFrom<PMProject>
					.InnerJoin<SchedulerServiceOrder>.On<SchedulerServiceOrder.projectID.IsEqual<PMProject.contractID>>
					.InnerJoin<SchedulerAppointment>.On<SchedulerAppointment.sOID.IsEqual<SchedulerServiceOrder.sOID>
						.And<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.assignableAppointmentID.FromCurrent>>>
					.View(this).View;

			var projectSelect = projectView.BqlSelect.WhereAnd<Where<PMProject.isActive.IsEqual<True>
				.And<PMProject.baseType.IsEqual<CT.CTPRType.project>>>>();

			HashSet<int?> employessInProject = null;
			PMProject restrictToProject = (PXResult<PMProject, SchedulerServiceOrder>) new PXView(this, true, projectSelect).SelectSingle();
			if (restrictToProject != null && restrictToProject.ContractID.Value != NonProject.ID)
			{
				var restrictToEmployeesSelect = new SelectFrom<SchedulerSuitableEmployee>
					.LeftJoin<EPEmployeePosition>.On<EPEmployeePosition.employeeID.IsEqual<SchedulerSuitableEmployee.bAccountID>
						.And<EPEmployeePosition.isActive.IsEqual<True>>>
					.InnerJoin<EPEmployeeContract>.On<EPEmployeeContract.employeeID.IsEqual<SchedulerSuitableEmployee.bAccountID>>
					.Where<EPEmployeeContract.contractID.IsEqual<@P.AsInt>>
					.View.ReadOnly(this);

				employessInProject = restrictToEmployeesSelect.Select<SchedulerSuitableEmployee>(new object[] { restrictToProject.ContractID.Value })
					.Select(x => x.BAccountID).ToHashSet();
			}

			var skilledEmployees = setup.DenyWarnBySkill == ID.ValidationType.NOT_VALIDATE
				? allStaffIds
				: GetStaff(null, new PXFilterRow[] { }, true, false, hasAssignableAppointment, hasAssignableSO, hasAssignableSODet)
					.Select(x => x.BAccountID)
					.ToHashSet();

			var licensedEmployees = setup.DenyWarnByLicense == ID.ValidationType.NOT_VALIDATE
				? allStaffIds
				: GetStaff(null, new PXFilterRow[] { }, false, true, hasAssignableAppointment, hasAssignableSO, hasAssignableSODet)
					.Select(x => x.BAccountID)
					.ToHashSet();

			var employeesInArea = setup.DenyWarnByGeoZone == ID.ValidationType.NOT_VALIDATE
				? allStaffIds
				: GetEmployeesByGeozone(hasAssignableSO);

			delegateResult.RowCast<SchedulerSuitableEmployee>().ForEach(employee =>
			{
				if (defaultEmployees.Contains(employee.BAccountID))
				{
					employee.Label = TX.CalendarMessages.EMPLOYEE_DEFAULT;
					employee.IsDefault = true;
				}

				if (employessInProject != null && !employessInProject.Contains(employee.BAccountID))
				{
					if (restrictToProject.RestrictToEmployeeList == true)
					{
					employee.Label = TX.CalendarMessages.EMPLOYEE_NOPROJECT;
						employee.IsNonRecommended = true;
					}
					employee.IsUnsuitable |= (restrictToProject.RestrictToEmployeeList == true);
				}

				if (!skilledEmployees.Contains(employee.BAccountID) && employee.IsUnsuitable != true)
				{
					employee.Label = TX.CalendarMessages.EMPLOYEE_NOSKILL;
					employee.IsUnsuitable |= (setup.DenyWarnBySkill == ID.ValidationType.PREVENT);
					employee.IsNonRecommended |= (setup.DenyWarnBySkill != ID.ValidationType.PREVENT);
				}

				if (!licensedEmployees.Contains(employee.BAccountID) && employee.IsUnsuitable != true)
				{
					employee.Label = TX.CalendarMessages.EMPLOYEE_NOLICENSE;
					employee.IsUnsuitable |= (setup.DenyWarnByLicense == ID.ValidationType.PREVENT);
					employee.IsNonRecommended |= (setup.DenyWarnByLicense != ID.ValidationType.PREVENT);
				}

				if (!employeesInArea.Contains(employee.BAccountID) && employee.IsUnsuitable != true)
				{
					employee.Label = TX.CalendarMessages.EMPLOYEE_NOAREA;
					employee.IsUnsuitable |= (setup.DenyWarnByGeoZone == ID.ValidationType.PREVENT);
					employee.IsNonRecommended |= (setup.DenyWarnByGeoZone != ID.ValidationType.PREVENT);
				}

				if (employee.IsUnsuitable == true)
				{
					employee.IsNonRecommended = false;
				}
			});

			return delegateResult;
		}

		protected HashSet<int?> GetEmployeesByGeozone(bool hasAssignableSO)
		{
			var employeesInArea = new HashSet<int?>();

			var serviceOrder = hasAssignableSO
				? new SelectFrom<SchedulerServiceOrder>
					.Where<SchedulerServiceOrder.sOID.IsEqual<SchedulerAppointmentFilter.assignableSOID.FromCurrent>>
					.View(this).SelectSingle()
				: new SelectFrom<SchedulerServiceOrder>
					.InnerJoin<SchedulerAppointment>.On<SchedulerAppointment.sOID.IsEqual<SchedulerServiceOrder.sOID>
						.And<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.assignableAppointmentID.FromCurrent>>>
					.View(this).SelectSingle();
			var postalCode = serviceOrder.PostalCode?.Trim() ?? "";

			var employeesWithGeozones = new SelectFrom<EPEmployee>
				.InnerJoin<FSGeoZoneEmp>.On<FSGeoZoneEmp.employeeID.IsEqual<EPEmployee.bAccountID>>
				.InnerJoin<FSGeoZonePostalCode>.On<FSGeoZonePostalCode.geoZoneID.IsEqual<FSGeoZoneEmp.geoZoneID>>
				.Where<EPEmployee.parentBAccountID.IsNotNull
					.And<EPEmployee.vStatus.IsNotEqual<VendorStatus.inactive>>
					.And<FSxEPEmployee.sDEnabled.IsEqual<True>>>
				.View(this).Select();

			foreach (PXResult<EPEmployee, FSGeoZoneEmp, FSGeoZonePostalCode> employeeWithGeozone in employeesWithGeozones)
			{
				FSGeoZoneEmp geoZoneEmp = (FSGeoZoneEmp)employeeWithGeozone;
				FSGeoZonePostalCode geoZonePostalCode = (FSGeoZonePostalCode)employeeWithGeozone;

				if (Regex.Match(postalCode, @geoZonePostalCode.PostalCode.Trim()).Success)
				{
					employeesInArea.Add((int?)geoZoneEmp.EmployeeID);
				}
			}

			return employeesInArea;
		}

		#endregion

		//#region AppointmentsWithNoRoom
		//[PXFilterable]
		//public SelectFrom<FSSchedulerAppointment>
		//	.InnerJoin<SchedulerFSServiceOrder>.On<SchedulerFSServiceOrder.sOID.IsEqual<FSSchedulerAppointment.sOID>>
		//	.Where<FSSchedulerAppointment.canceled.IsEqual<False>
		//		.And<FSSchedulerAppointment.completed.IsEqual<False>>
		//		.And<FSSchedulerAppointment.closed.IsEqual<False>>
		//		.And<SchedulerFSServiceOrder.roomID.IsNull>
		//		>
		//	.View.ReadOnly AppointmentsWithNoRoom;
		//#endregion

		#region AppointmentsAllStaff
		// Not a real query -- only here to provide names for UI
		[PXFilterable]
		public VendorSelectBase
			.LeftJoin<SchedulerAppointmentEmployee>.On<SchedulerAppointmentEmployee.employeeID.IsEqual<Vendor.bAccountID>>
			.LeftJoin<SchedulerAppointment>.On<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentEmployee.appointmentID>>
			.LeftJoin<SchedulerServiceOrder>.On<SchedulerServiceOrder.sOID.IsEqual<SchedulerAppointment.sOID>>
			.LeftJoin<FSAppointmentDet>.On<FSAppointmentDet.appointmentID.IsEqual<SchedulerAppointment.appointmentID>>
			.LeftJoin<SchedulerEmployeeInventoryItem>.On<SchedulerEmployeeInventoryItem.inventoryID.IsEqual<FSAppointmentDet.inventoryID>>
			.LeftJoin<FSServiceSkill>.On<FSServiceSkill.serviceID.IsEqual<FSAppointmentDet.inventoryID>>
			.View.ReadOnly AppointmentsAllStaff;

		[PXHidden]
		public VendorSelectBase
			.Where<Vendor.vStatus.IsNotEqual<VendorStatus.inactive>
				.And<FSxEPEmployee.sDEnabled.IsEqual<True>
					.Or<FSxVendor.sDEnabled.IsEqual<True>>>>
			.AggregateTo<GroupBy<Vendor.bAccountID>>
			.View AppointmentsAllStaff_Employees;

		[PXHidden]
		public SelectFrom<Vendor>
			.LeftJoin<EPEmployee>.On<Vendor.bAccountID.IsEqual<EPEmployee.bAccountID>>
			.LeftJoin<FSTimeSlot>.On<FSTimeSlot.employeeID.IsEqual<Vendor.bAccountID>
				.And<FSTimeSlot.timeStart.IsLessEqual<SchedulerDatesFilter.dateEnd.FromCurrent>
				.And<FSTimeSlot.timeEnd.IsGreaterEqual<SchedulerDatesFilter.dateBegin.FromCurrent>>
				.And<FSTimeSlot.slotLevel.IsNotEqual<Zero>>
				.And<FSTimeSlot.scheduleType.IsEqual<ListField_ScheduleType.Availability>>>>
			.Where<Vendor.bAccountID.IsIn<@P.AsInt>>
			.View AppointmentsAllStaff_TimeSlots;

		// TODO: Do we need to check access rights here? How to display appointments when access to Customer is restricted?
		[PXHidden]
		public AppointmentEmployeeSelectBase
			.LeftJoin<EPEmployee>.On<SchedulerAppointmentEmployee.employeeID.IsEqual<EPEmployee.bAccountID>>
			.Where<SchedulerAppointment.scheduledDateTimeBegin.IsLessEqual<SchedulerDatesFilter.dateEnd.FromCurrent>
				.And<SchedulerAppointment.scheduledDateTimeEnd.IsGreaterEqual<SchedulerDatesFilter.dateBegin.FromCurrent>>
				.And<Brackets<
					SchedulerAppointment.isVisible.IsEqual<True>
					.Or<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.searchAppointmentID.FromCurrent>>>
				.And<SchedulerAppointmentEmployee.employeeID.IsIn<@P.AsInt>>>>
			.AggregateTo<GroupBy<SchedulerAppointment.appointmentID, GroupBy<SchedulerAppointmentEmployee.employeeID>>>
			.View.ReadOnly AppointmentsAllStaff_Appointments;

		[PXHidden]
		public AppointmentEmployeeSelectBase
			.Where<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.searchAppointmentID.FromCurrent>
				.And<SchedulerAppointmentEmployee.employeeID.IsIn<@P.AsInt>>>
			.View.ReadOnly AppointmentsAllStaff_HighlightedAppointment;

		[PXHidden]
		public AppointmentsNoEmployeesSelectBase
			.Where<SchedulerAppointment.scheduledDateTimeBegin.IsLessEqual<SchedulerDatesFilter.dateEnd.FromCurrent>
				.And<SchedulerAppointment.scheduledDateTimeEnd.IsGreaterEqual<SchedulerDatesFilter.dateBegin.FromCurrent>>
				.And<SchedulerAppointmentEmployee.employeeID.IsNull>
				.And<Brackets<
					SchedulerAppointment.canceled.IsEqual<False>>
					.And<SchedulerAppointment.completed.IsEqual<False>>
					.And<SchedulerAppointment.closed.IsEqual<False>>
					.Or<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.searchAppointmentID.FromCurrent>>>
				.And<AccessRightsCheckClause>>
			.AggregateTo<GroupBy<SchedulerAppointment.appointmentID>>
			.View.ReadOnly AppointmentsAllStaff_NoEmployee;

		[PXHidden]
		public AppointmentsNoEmployeesSelectBase
			.Where<SchedulerAppointmentEmployee.employeeID.IsNull
				.And<SchedulerAppointment.appointmentID.IsEqual<SchedulerAppointmentFilter.searchAppointmentID.FromCurrent>>
				.And<AccessRightsCheckClause>>
			.View.ReadOnly AppointmentsAllStaff_NoEmployeeHighlighted;

		protected virtual IEnumerable appointmentsAllStaff()
		{
			// We're packing TimeSlots (AppointmentsAllStaff_TimeSlots) and appointments (AppointmentsAllStaff_Appointments)
			// in a sinlgle view. That is due to the fact that these data are operated as a whole from the client grid: same filters, synchronous update
			// TODO: check how we can separate this view in 2 parts.

			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };

			_dataHandler.StoreDatesFilter(DatesFilter.Current, PXContext.GetScreenID());

			var employeeDACs = new string[] { nameof(Vendor), nameof(EPEmployee), nameof(SchedulerEmployeeSkill),
				nameof(SchedulerEmployeeLicenseType), nameof(FSGeoZoneEmp), nameof(SchedulerEmployeeGeoZone), nameof(BranchAlias), nameof(SchedulerEmployeeInventoryItem) };

			var staff = GetStaff(PXView.Searches, PXView.Filters.ForDACs(employeeDACs, true));
			var employees = staff.Select(x => x.BAccountID).ToList();
			var employeeParams = new List<int?>[] { employees };
			var filter = AppointmentFilter.SelectSingle();
			var mainFilter = MainAppointmentFilter.SelectSingle();
			var keepFilters = !(filter?.SearchAppointmentID > 0) || HighlightedEntriesCountMatches(employeeParams);
			var searches = keepFilters ? PXView.Searches : new object[] { };
			var filters = keepFilters ? PXView.Filters : new PXFilterRow[] { };
			var employeeFilters = filters.ForDACs(employeeDACs, true);
			var mainFilters = filters.ExceptForDACs(employeeDACs, true);

			if (!keepFilters)
			{
				staff = GetStaff(searches, employeeFilters);
				employees = staff.Select(x => x.BAccountID).ToList();
				employeeParams = new List<int?>[] { employees };
				mainFilter.ResetFilters = true;
				MainAppointmentFilter.Cache.Update(filter);
			}
			if (employeeParams[0].Count == 0) return delegateResult;

			using (new PXFieldScope(AppointmentsAllStaff_TimeSlots.View, GetAppointmentFieldScopeFields()))
			{
				(int startRow, int totalRows) = (0, 0);
				var timeSlots = AppointmentsAllStaff_TimeSlots.View.Select(PXView.Currents, employeeParams, searches,
					PXView.SortColumns, PXView.Descendings, new PXFilterRow[] { }, ref startRow, PXView.MaximumRows, ref totalRows);

				List<FSTimeSlot> vendorTimeSlots = null;

				foreach (PXResult<Vendor, EPEmployee, FSTimeSlot> entry in timeSlots)
				{
					Vendor v = entry;
					if (v.Type == BAccountType.VendorType)
					{
						if (vendorTimeSlots is null)
						{
							vendorTimeSlots = GetVendorTimeSlots();
						}

						if (vendorTimeSlots.Count == 0)
						{
							delegateResult.Add(entry);
						}
						else
						{
							foreach (var ts in vendorTimeSlots)
							{
								Vendor vendor = entry;
								ts.EmployeeID = vendor.BAccountID;
								delegateResult.Add(new PXResult<Vendor, EPEmployee, FSTimeSlot>(entry, entry, ts));
							}
						}
					}
					else
					{
						delegateResult.Add(entry);
					}
				}
			}

			using (new PXFieldScope(AppointmentsAllStaff_Appointments.View, GetAppointmentFieldScopeFields()))
			{
				(int startRow, int totalRows) = (0, 0);
				var appointments = AppointmentsAllStaff_Appointments.View.Select(PXView.Currents, employeeParams, null,
					PXView.SortColumns, PXView.Descendings, null, ref startRow, PXView.MaximumRows, ref totalRows);

				(startRow, totalRows) = (0, 0);
				var filteredAppointments = AppointmentsAllStaff_Appointments.View
					.Select(PXView.Currents, employeeParams, searches,
						PXView.SortColumns, PXView.Descendings, mainFilters,
						ref startRow, PXView.MaximumRows, ref totalRows)
					.RowCast<SchedulerAppointment>();
				var filteredAppointmentsIDs = filteredAppointments.Select(obj => obj.AppointmentID).ToHashSet();
				foreach (PXResult<Vendor, SchedulerAppointmentEmployee, SchedulerAppointment, SchedulerServiceOrder, FSAppointmentDet, InventoryItem, FSGeoZonePostalCode, FSGeoZone, FSServiceLicenseType, FSLicenseType, FSServiceSkill, FSSkill, EPEmployee> entry in appointments)
				{
					SchedulerAppointment appointment = entry;
					SchedulerAppointmentEmployee appointmentEmployee = entry;
					appointmentEmployee.IsFilteredOut = !filteredAppointmentsIDs.Contains(appointment.AppointmentID);
					delegateResult.Add(entry);
				}
			}

			using (new PXFieldScope(AppointmentsAllStaff_NoEmployee.View, GetAppointmentFieldScopeFields()))
			{
				(int startRow, int totalRows) = (0, 0);
				var appointments = AppointmentsAllStaff_NoEmployee.View.Select(PXView.Currents, PXView.Parameters, searches,
					PXView.SortColumns, PXView.Descendings, mainFilters, ref startRow, PXView.MaximumRows, ref totalRows);

				foreach (PXResult<SchedulerAppointment, SchedulerAppointmentEmployee, SchedulerServiceOrder> it in appointments)
				{
					delegateResult.Add(new PXResult<Vendor, EPEmployee, SchedulerAppointment, SchedulerAppointmentEmployee, SchedulerServiceOrder>(
						new Vendor(), new EPEmployee(), it, it, it));
				}
			}

			// We need to clear it on the server side:
			// Switching to another tab issues a <grid> request, and it doesn't contain updated views from the client
			filter.SearchAppointmentID = 0;
			AppointmentFilter.Cache.SetStatus(filter, PXEntryStatus.Modified); // Push into Cache

			return delegateResult;
		}

		protected List<Vendor> GetStaff(
			object[] searches,
			PXFilterRow[] filters,
			bool filterBySkills = true,
			bool filterByLicenses = true,
			bool useAssignableAppointment = false,
			bool useAssignableSO = false,
			bool useAssignableSODet = false
			)
		{
			(int startRow, int totalRows) = (0, 0);
			var command = AppointmentsAllStaff_Employees.View.BqlSelect;
			var parameters = new object[] { };
			List<int?> serviceIDs = null;

			var serviceFilters = filters.ForDACs(new string[] { nameof(SchedulerEmployeeInventoryItem) });
			if (useAssignableAppointment)
			{
				var servicesSelect = new SelectFrom<SchedulerEmployeeInventoryItem>
					.InnerJoin<FSAppointmentDet>.On<FSAppointmentDet.inventoryID.IsEqual<SchedulerEmployeeInventoryItem.inventoryID>>
					.Where<SchedulerEmployeeInventoryItem.itemType.IsEqual<INItemTypes.serviceItem>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.noSales>>
					.And<FSAppointmentDet.appointmentID.IsEqual<SchedulerAppointmentFilter.assignableAppointmentID.FromCurrent>>>
					.View.ReadOnly(this);

				var services = servicesSelect.Select<SchedulerEmployeeInventoryItem>();
				serviceIDs = services.Select(obj => obj.InventoryID).ToList();
			}
			else if (useAssignableSO)
			{
				var servicesSelect = new SelectFrom<SchedulerEmployeeInventoryItem>
					.InnerJoin<FSSODet>.On<FSSODet.inventoryID.IsEqual<SchedulerEmployeeInventoryItem.inventoryID>>
					.Where<SchedulerEmployeeInventoryItem.itemType.IsEqual<INItemTypes.serviceItem>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.noSales>>
					.And<FSSODet.lineType.IsEqual<ListField_LineType_UnifyTabs.Service>>
					.And<FSSODet.status.IsEqual<FSSODet.status.ScheduleNeeded>>
					.And<FSSODet.sOID.IsEqual<SchedulerAppointmentFilter.assignableSOID.FromCurrent>>>
					.View(this).View;

				var servicesSelectCommand = servicesSelect.BqlSelect;
				if (useAssignableSODet) {
					servicesSelectCommand = servicesSelect.BqlSelect.WhereAnd<
						Where<FSSODet.sODetID.IsEqual<SchedulerAppointmentFilter.assignableSODetID.FromCurrent>>>();
				}

				var services = servicesSelectCommand.SelectReadonly<SchedulerEmployeeInventoryItem>(this, null);
				serviceIDs = services.Select(obj => obj.InventoryID).ToList();
			}
			else if (serviceFilters.Length > 0)
			{
				var servicesSelect = new SelectFrom<SchedulerEmployeeInventoryItem>
					.Where<SchedulerEmployeeInventoryItem.itemType.IsEqual<INItemTypes.serviceItem>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>>
					.And<SchedulerEmployeeInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.noSales>>>
					.View.ReadOnly(this);

				var services = servicesSelect.View.Select(PXView.Currents, null, null,
						null, null, serviceFilters, ref startRow, PXView.MaximumRows, ref totalRows).RowCast<SchedulerEmployeeInventoryItem>();
				serviceIDs = services.Select(obj => obj.InventoryID).ToList();
			}

			if (serviceIDs != null)
			{
				foreach (var serviceId in serviceIDs)
				{
					// given Service, Employee
					//   doesn't exist Service.Skill that
					//     doesn't exist in the list of the Employee's skills

					if (filterBySkills)
					{
						command = command.WhereAnd<Where<
							Not<Exists<SelectFrom<FSServiceSkill>
								.Where<FSServiceSkill.serviceID.IsEqual<@P.AsInt>
								.And<Not<Exists<SelectFrom<FSEmployeeSkill>
									.Where<FSEmployeeSkill.skillID.IsEqual<FSServiceSkill.skillID>
									.And<FSEmployeeSkill.employeeID.IsEqual<Vendor.bAccountID>>>>>>>>>>>();
						parameters = parameters.Append(serviceId);
					}

					if (filterByLicenses)
					{
						command = command.WhereAnd<Where<
							Not<Exists<SelectFrom<FSServiceLicenseType>
								.Where<FSServiceLicenseType.serviceID.IsEqual<@P.AsInt>
								.And<Not<Exists<SelectFrom<FSLicense>
									.Where<FSLicense.licenseTypeID.IsEqual<FSServiceLicenseType.licenseTypeID>
									.And<FSLicense.employeeID.IsEqual<Vendor.bAccountID>>>>>>>>>>>();
						parameters = parameters.Append(serviceId);
					}
				}
			}
			var view = new PXView(this, true, command);

			(startRow, totalRows) = (0, 0);
			var employeeFilters = filters.ExceptForDACs(new string[] { nameof(SchedulerEmployeeInventoryItem) });
			var employees = view.Select(PXView.Currents, parameters, searches,
				PXView.SortColumns, PXView.Descendings, employeeFilters, ref startRow, MAXIMUM_ROWS, ref totalRows)
				.RowCast<Vendor>();

			return employees.ToList();
		}

		protected bool HighlightedEntriesCountMatches(List<int?>[] employeeParams)
		{
			var appointment = HighlightedSearchAppointment.SelectSingle();
			if (appointment == null) return false;

			(int startRow, int totalRows) = (0, 0);
			if (appointment.StaffCntr == 0)
			{
				var entries = AppointmentsAllStaff_NoEmployeeHighlighted.View.Select(PXView.Currents, null, PXView.Searches, PXView.SortColumns,
					PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows);
				return entries.Count > 0;
			}
			else
			{
				var entries = AppointmentsAllStaff_HighlightedAppointment.View.Select(PXView.Currents, employeeParams, PXView.Searches,
					PXView.SortColumns, PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows);
				return entries.Count == appointment.StaffCntr;
			}
		}
		#endregion

		#region EmployeeDevices
		public PXSelectJoin<PX.SM.UserPreferences,
				InnerJoin<EPEmployee,
					On<EPEmployee.userID, Equal<PX.SM.UserPreferences.userID>>>,
				Where<
					EPEmployee.bAccountID, Equal<Required<EPEmployee.bAccountID>>>> UserPreferencesByEmployee;

		public SelectFrom<SchedulerTrackingHistory>
			.View.ReadOnly EmployeeDevices;

		protected virtual IEnumerable employeeDevices()
		{
			var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
			PXFilterRow[] filters = PXView.Filters;
			var devicesFilter = DevicesFilter.SelectSingle();
			if (string.IsNullOrEmpty(devicesFilter.SelectedEmployeeIDs) || Accessinfo.BusinessDate == null || PXTimeZoneInfo.Now == null)
			{
				return delegateResult;
			}


			var currentDate = (DateTime)PXDBDateAndTimeAttribute.CombineDateTime(Accessinfo.BusinessDate.Value, PXTimeZoneInfo.Now);

			// TODO: clarify requirement with analysts
			if (DatesFilter.Current.DateBegin > currentDate
				|| DatesFilter.Current.DateEnd < currentDate)
			{
				return delegateResult;
			}

			var employeeIDsRaw = devicesFilter.SelectedEmployeeIDs.Split(';');
			var employeeIDs = new List<int>();
			foreach (var employeeIDRaw in employeeIDsRaw)
			{
				int employeeID;
				if (int.TryParse(employeeIDRaw, out employeeID))
				{
					employeeIDs.Add(employeeID);
				}
			}

			if (employeeIDs.Count == 0)
			{
				return delegateResult;
			}

			foreach (var staffId in employeeIDs)
			{
				PX.SM.UserPreferences userPreferencesRow = UserPreferencesByEmployee.SelectSingle(staffId);
				if (userPreferencesRow != null)
				{
					FSxUserPreferences fsxUserPreferencesRow = PXCache<PX.SM.UserPreferences>.GetExtension<FSxUserPreferences>(userPreferencesRow);
					if (fsxUserPreferencesRow == null || fsxUserPreferencesRow.TrackLocation != true)
					{
						continue;
					}
				}

				var trackingCommand = new SelectFrom<PX.FS.FSGPSTrackingHistory>
								.InnerJoin<PX.FS.FSGPSTrackingRequest>
									.On<PX.FS.FSGPSTrackingRequest.trackingID.IsEqual<PX.FS.FSGPSTrackingHistory.trackingID>>
								.InnerJoin<PX.SM.Users>
									.On<PX.SM.Users.username.IsEqual<PX.FS.FSGPSTrackingRequest.userName>>
								.InnerJoin<EPEmployee>
									.On<EPEmployee.userID.IsEqual<PX.SM.Users.pKID>>
								.Where<EPEmployee.bAccountID.IsEqual<@P.AsInt>>
								.OrderBy<Desc<PX.FS.FSGPSTrackingHistory.executionDate>>();

				var view = new PXView(this, true, trackingCommand);
				using (new PXFieldScope(view, GetTrackingHistoryFieldScopeFields()))
				{
					var record = (PXResult<PX.FS.FSGPSTrackingHistory, PX.FS.FSGPSTrackingRequest, PX.SM.Users, EPEmployee>) view.SelectSingle(staffId);
					if (record == null)
						continue;

					EPEmployee employee = record;
					PX.SM.Users user = record;
					PX.FS.FSGPSTrackingHistory trackingRecord = record;

					delegateResult.Add(new SchedulerTrackingHistory
					{
						BAccountID = employee.BAccountID,
						FullName = user.FullName,
						ExecutionDate = trackingRecord.ExecutionDate,
						Latitude = trackingRecord.Latitude,
						Longitude = trackingRecord.Longitude,
						Altitude = trackingRecord.Altitude,
					});
				}

			}

			return delegateResult;
		}
		#endregion

		#region CacheAttached
		//public virtual void _(Events.CacheAttached<FSSrvOrdType.postToSOSIPM> e)
		//{

		//}
		//public virtual void _(Events.CacheAttached<FSSrvOrdType.allowInventoryItems> e)
		//{

		//}

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBString(2, IsFixed = true)]
		[PXUIField(DisplayName = TX.CalendarMessages.STAFF_TYPE, Visible = true)]
		[BAccountType.SalesPersonTypeList]
		public virtual void _(Events.CacheAttached<Vendor.type> e) { }

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBString(2, IsFixed = true)]
		[PXUIField(DisplayName = TX.CalendarMessages.STAFF_TYPE, Visible = true)]
		[BAccountType.SalesPersonTypeList]
		public virtual void _(Events.CacheAttached<FSSOEmployee.type> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = TX.CustomTextFields.STAFF_MEMBER_ID, Visible = true)]
		[PXSelector(typeof(SearchFor<Vendor.acctCD>
			.In<SelectFrom<Vendor>
			.LeftJoin<EPEmployee>.On<Vendor.bAccountID.IsEqual<EPEmployee.bAccountID>>
			.Where<Vendor.vStatus.IsNotEqual<VendorStatus.inactive>
				.And<FSxEPEmployee.sDEnabled.IsEqual<True>
					.Or<FSxVendor.sDEnabled.IsEqual<True>>>>>),
			new Type[] { typeof(Vendor.acctCD), typeof(Vendor.acctName), typeof(Vendor.type) },
			DescriptionField = typeof(Vendor.acctName),
			CacheGlobal = true)]
		public virtual void _(Events.CacheAttached<Vendor.acctCD> e) { }
		#endregion

		#region MergeAttributes
		#region Remove not needed long-loading attributes

		#region BAccount.acctCD
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXDimensionSelectorAttribute))]
		public virtual void _(Events.CacheAttached<BAccount.acctCD> e) { }
		#endregion

		#region FSSODet.inventoryID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXDimensionSelectorAttribute))]
		public virtual void _(Events.CacheAttached<FSSODet.inventoryID> e) { }
		#endregion

		#region FSSrvOrdType.postToSOSIPM
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXFormulaAttribute))]
		public virtual void _(Events.CacheAttached<FSSrvOrdType.postToSOSIPM> e) { }
		#endregion

		#region FSSrvOrdType.allowInventoryItems
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXFormulaAttribute))]
		public virtual void _(Events.CacheAttached<FSSrvOrdType.allowInventoryItems> e) { }
		#endregion

		#region Vendor.included
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXUnboundDefaultAttribute))]
		public virtual void _(Events.CacheAttached<Vendor.included> e) { }
		#endregion
		#endregion

		#region Location.locationID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(PXDimensionSelectorAttribute))]
		[PXSelector(typeof(Search<Location.locationID,
			Where<Location.isActive, Equal<True>,
				And<Where<Location.locType, Equal<LocTypeList.customerLoc>, Or<Location.locType, Equal<LocTypeList.combinedLoc>>>>>
			>),
			new Type[] { typeof(Location.locationID), typeof(Location.descr), typeof(Location.bAccountID) },
			CacheGlobal = true,
			SubstituteKey = typeof(Location.locationCD),
			DescriptionField = typeof(Location.descr))]
		public virtual void _(Events.CacheAttached<SchedulerServiceOrder.locationID> e) { }
		#endregion

		#region InventoryItem.inventoryID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBInt()]
		[PXUIField(DisplayName = "Inventory ID")]
		[PXRestrictor(typeof(Where<InventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>
			.And<InventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>>
			.And<InventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.noSales>>>),
			IN.Messages.InventoryItemIsInStatus, typeof(InventoryItem.itemStatus))]
		[PXRestrictor(typeof(Where<InventoryItem.itemType.IsEqual<INItemTypes.serviceItem>>),
			TX.CalendarMessages.WARNING_INVENTORY_ITEM_MUST_BE_SERVICE_TYPE)]
		[PXSelector(typeof(SearchFor<InventoryItem.inventoryID>),
			new Type[] { typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr), typeof(InventoryItem.itemClassID) },
			SubstituteKey = typeof(InventoryItem.inventoryCD),
			DescriptionField = typeof(InventoryItem.descr))]
		public virtual void _(Events.CacheAttached<InventoryItem.inventoryID> e) { }
		#endregion

		#region INItemClass.itemClassID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBInt()]
		[PXUIField(DisplayName = "Service Class")]
		[PXSelector(typeof(Search<INItemClass.itemClassID,
			Where<INItemClass.itemType, Equal<INItemTypes.serviceItem>>>),
			SubstituteKey = typeof(INItemClass.itemClassCD),
			DescriptionField = typeof(INItemClass.descr))]
		public virtual void _(Events.CacheAttached<INItemClass.itemClassID> e) { }
		#endregion

		#region FSSODet.projectTaskID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(Search<PMTask.taskID,
			Where<PMTask.isCancelled, Equal<False>,
				And<PMTask.isCompleted, Equal<False>>>>),
			SubstituteKey = typeof(PMTask.taskCD),
			DescriptionField = typeof(PMTask.description))]
		public virtual void _(Events.CacheAttached<FSSODet.projectTaskID> e) { }
		#endregion

		#region FSSODet.SMequipmentID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(Search<FSEquipment.SMequipmentID>),
			CacheGlobal = true,
			SubstituteKey = typeof(FSEquipment.refNbr),
			DescriptionField = typeof(FSEquipment.descr))]
		public virtual void _(Events.CacheAttached<FSSODet.SMequipmentID> e) { }
		#endregion
		#region FSAppointmentDet.SMequipmentID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(Search<FSEquipment.SMequipmentID>),
			CacheGlobal = true,
			SubstituteKey = typeof(FSEquipment.refNbr),
			DescriptionField = typeof(FSEquipment.descr))]
		public virtual void _(Events.CacheAttached<FSAppointmentDet.SMequipmentID> e) { }
		#endregion

		#region FSSODet.newTargetEquipmentLineNbr>
		//[PXMergeAttributes(Method = MergeMethod.Merge)]
		//[PXSelector(typeof(Search<FSSODet.SMequipmentID>), CacheGlobal = true, SubstituteKey = typeof(FSEquipment.refNbr),
		//	DescriptionField = typeof(FSEquipment.descr))]
		//public virtual void _(Events.CacheAttached<FSSODet.newTargetEquipmentLineNbr> e) { }
		#endregion

		#region FSSODet.componentID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXSelector(typeof(Search<FSModelTemplateComponent.componentID,
			Where<FSModelTemplateComponent.active, Equal<True>>>),
			CacheGlobal = true,
			SubstituteKey = typeof(FSModelTemplateComponent.componentCD),
			DescriptionField = typeof(FSModelTemplateComponent.descr))]
		public virtual void _(Events.CacheAttached<FSSODet.componentID> e) { }
		#endregion

		#region FSSODet.costCodeID
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXRemoveBaseAttribute(typeof(CostCodeDimensionSelectorAttribute))]
		[PXSelector(typeof(Search<PMCostCode.costCodeID,
			Where<PMCostCode.isActive, Equal<True>>>),
			CacheGlobal = true,
			SubstituteKey = typeof(PMCostCode.costCodeCD),
			DescriptionField = typeof(PMCostCode.description))]
		public virtual void _(Events.CacheAttached<FSSODet.costCodeID> e) { }
		#endregion

		#endregion

		public SchedulerMaint()
		: base()
		{
			PXUIFieldAttribute.SetDisplayName<SchedulerServiceOrder.docDesc>(Caches[typeof(SchedulerServiceOrder)], TX.CalendarMessages.SO_DESCR);
			PXUIFieldAttribute.SetDisplayName<SchedulerServiceOrder.locationID>(Caches[typeof(SchedulerServiceOrder)], TX.CalendarMessages.SO_LOCATION);
			PXUIFieldAttribute.SetDisplayName<FSSODet.tranDesc>(Caches[typeof(FSSODet)], TX.CalendarMessages.SODET_DESCR);
			PXUIFieldAttribute.SetDisplayName<BranchAlias.branchCD>(Caches[typeof(BranchAlias)], TX.CalendarMessages.EMPLOYEE_BRANCH);
			PXUIFieldAttribute.SetDisplayName<BranchAlias.acctName>(Caches[typeof(BranchAlias)], TX.CalendarMessages.EMPLOYEE_BRANCH_NAME);
			PXUIFieldAttribute.SetDisplayName<FSGeoZone.descr>(Caches[typeof(FSGeoZone)], TX.CalendarMessages.GEOZONE_DESCR);

			PXUIFieldAttribute.SetVisible<FSTimeSlot.timeStart>(Caches[typeof(FSTimeSlot)], null, false);
			PXUIFieldAttribute.SetVisible<FSTimeSlot.timeEnd>(Caches[typeof(FSTimeSlot)], null, false);
			PXUIFieldAttribute.SetVisible<FSTimeSlot.employeeID>(Caches[typeof(FSTimeSlot)], null, false);
			PXUIFieldAttribute.SetVisible<FSSODet.estimatedDuration>(Caches[typeof(FSSODet)], null, false);
			PXUIFieldAttribute.SetVisible<FSSODet.lineNbr>(Caches[typeof(FSSODet)], null, false);
			PXUIFieldAttribute.SetVisible<FSSODet.inventoryID>(Caches[typeof(FSSODet)], null, false);
			PXUIFieldAttribute.SetVisible<FSSODet.status>(Caches[typeof(FSSODet)], null, false);
			PXUIFieldAttribute.SetVisible<SchedulerServiceOrder.sOID>(Caches[typeof(SchedulerServiceOrder)], null, false);

			PXUIFieldAttribute.SetVisible<SchedulerServiceOrder.projectID>(Caches[typeof(SchedulerServiceOrder)], null, true);
			PXUIFieldAttribute.SetVisible<SchedulerServiceOrder.contactID>(Caches[typeof(SchedulerServiceOrder)], null, true);

			PXUIFieldAttribute.SetDisplayName<SchedulerAppointment.status>(SelectedAppointment.Cache, TX.CalendarMessages.APPT_STATUS_SHORT);
			PXUIFieldAttribute.SetDisplayName<SchedulerAppointment.scheduledDateTimeBegin>(SelectedAppointment.Cache, TX.CalendarMessages.APPT_START_SHORT);
			PXUIFieldAttribute.SetDisplayName<SchedulerAppointment.scheduledDateTimeEnd>(SelectedAppointment.Cache, TX.CalendarMessages.APPT_END_SHORT);
			PXUIFieldAttribute.SetDisplayName<SchedulerServiceOrder.refNbr>(SelectedSO.Cache, TX.CalendarMessages.SO_REFNBR_SHORT);
			PXUIFieldAttribute.SetDisplayName<SchedulerServiceOrder.status>(SelectedSO.Cache, TX.CalendarMessages.SO_STATUS_SHORT);
			PXUIFieldAttribute.SetDisplayName<SchedulerServiceOrder.docDesc>(SelectedSO.Cache, TX.CalendarMessages.SO_DESCR_SHORT);
			PXUIFieldAttribute.SetDisplayName<SchedulerServiceOrder.projectID>(SelectedSO.Cache, TX.CalendarMessages.SO_PROJECT);
			PXUIFieldAttribute.SetDisplayName<SchedulerServiceOrder.waitingForParts>(SelectedSO.Cache, TX.CalendarMessages.SO_WAITING_FOR_PARTS);

			PXUIFieldAttribute.SetRequired<SchedulerAppointment.scheduledDateTimeBegin>(SelectedAppointment.Cache, false);
			PXUIFieldAttribute.SetRequired<SchedulerAppointment.scheduledDateTimeEnd>(SelectedAppointment.Cache, false);
			PXUIFieldAttribute.SetRequired<SchedulerServiceOrder.projectID>(SelectedSO.Cache, false);
			PXUIFieldAttribute.SetRequired<SchedulerServiceOrder.branchLocationCD>(SelectedSO.Cache, false);

			PXUIFieldAttribute.SetDisplayName<Vendor.acctName>(Caches[typeof(Vendor)], TX.CustomTextFields.STAFF_MEMBER_NAME);

			PXUIFieldAttribute.SetDisplayName<FSServiceLicenseType.licenseTypeID>(Caches[typeof(FSServiceLicenseType)], TX.CalendarMessages.LICENSE_TYPE_ID);
			PXUIFieldAttribute.SetDisplayName<FSLicenseType.descr>(Caches[typeof(FSLicenseType)], TX.CalendarMessages.LICENSE_TYPE_DESCR);
			PXUIFieldAttribute.SetDisplayName<FSSkill.descr>(Caches[typeof(FSSkill)], TX.CalendarMessages.SKILL_DESCR);

			//CacheGlobal
			//FSSelectorBusinessAccount_CU_PR_VC

			// TODO: sort it out -- do we need any of those
			//PXUIFieldAttribute.SetEnabled(SelectedAppointment.Cache, null, false);
			//PXUIFieldAttribute.SetEnabled(SelectedAppointment_SO.Cache, null, false);
			//PXUIFieldAttribute.SetEnabled(SelectedAppointment_Customer.Cache, null, false);
			//PXUIFieldAttribute.SetEnabled(SelectedAppointment_Contact.Cache, null, false);
			//PXUIFieldAttribute.SetEnabled(SelectedAppointment_Employees.Cache, null, false);
			//SelectedAppointment.Cache.AllowSelect = false;
			//SelectedAppointment.Cache.AllowUpdate = false;
			//SelectedAppointment.Cache.AllowInsert = false;
			//SelectedAppointment.Cache.AllowDelete = false;
		}

		public virtual List<Type> GetSOFieldScopeFields()
		{
			List<Type> appointmentsFields = new List<Type>();
			var fields = new[] {
				typeof(Vendor.bAccountID),
				typeof(Vendor.acctCD),
				typeof(Vendor.acctName),
				typeof(Vendor.bAccountID),
				typeof(FSSOEmployee.employeeID),
				typeof(FSSOEmployee.type),
				typeof(BranchAlias.branchCD),
				typeof(BranchAlias.acctName),
				// FSServiceOrder
				typeof(SchedulerServiceOrder.srvOrdType),
				typeof(SchedulerServiceOrder.refNbr),
				typeof(SchedulerServiceOrder.sOID),
				typeof(SchedulerServiceOrder.status),
				typeof(SchedulerServiceOrder.customerID),
				typeof(SchedulerServiceOrder.estimatedDurationTotal),
				typeof(SchedulerServiceOrder.priority),
				typeof(SchedulerServiceOrder.severity),
				typeof(SchedulerServiceOrder.docDesc),
				typeof(SchedulerServiceOrder.sLAETA),
				typeof(SchedulerServiceOrder.docDesc),
				typeof(SchedulerServiceOrder.projectID),
				typeof(SchedulerServiceOrder.custPORefNbr),
				typeof(SchedulerServiceOrder.branchLocationCD),
				typeof(SchedulerServiceOrder.serviceContractRefNbr),
				typeof(SchedulerServiceOrder.waitingForParts),
				typeof(SchedulerServiceOrder.orderDate),
				typeof(SchedulerServiceOrder.createdDateTime),
				typeof(SchedulerServiceOrder.assignedEmpID),
				typeof(SchedulerServiceOrder.locationID),
				typeof(SchedulerServiceOrder.contactID),
				// Customer
				typeof(SchedulerServiceOrder.customerAcctCD),
				typeof(SchedulerServiceOrder.customerAcctName),
				typeof(SchedulerServiceOrder.customerClassID),
				// Contact
				typeof(SchedulerServiceOrder.phone1),
				typeof(SchedulerServiceOrder.email),
				// FSAddress
				typeof(SchedulerServiceOrder.addressLine1),
				typeof(SchedulerServiceOrder.addressLine2),
				typeof(SchedulerServiceOrder.city),
				typeof(SchedulerServiceOrder.state),
				typeof(SchedulerServiceOrder.city),
				typeof(SchedulerServiceOrder.postalCode),
				typeof(SchedulerServiceOrder.countryID),
				typeof(SchedulerServiceOrder.fullAddress),
				// Branch
				typeof(SchedulerServiceOrder.branchCD),
				typeof(SchedulerServiceOrder.branchName),
				// FSBranchLocation
				typeof(SchedulerServiceOrder.branchLocationCD),
				typeof(SchedulerServiceOrder.branchLocationDescr),
				// FSProblem
				typeof(SchedulerServiceOrder.problemCD),
				typeof(SchedulerServiceOrder.problemDescr),

				typeof(FSSODet.sODetID),
				typeof(FSSODet.lineNbr),
				typeof(FSSODet.refNbr),
				typeof(FSSODet.estimatedDuration),
				typeof(FSSODet.tranDesc),
				typeof(FSSODet.inventoryID),
				typeof(FSSODet.sOLineType),
				typeof(FSSODet.isPrepaid), 
				typeof(FSSODet.projectTaskID),
				typeof(FSSODet.SMequipmentID),
				typeof(FSSODet.componentID),
				typeof(FSSODet.equipmentLineRef),
				typeof(FSSODet.discountSequenceID),
				typeof(FSSODet.status),
				typeof(FSSODet.costCodeID),
				typeof(FSSODet.costCodeDescr),
				typeof(InventoryItem.inventoryID),
				typeof(FSServiceSkill.skillID),
				typeof(FSSkill.descr),
				typeof(FSServiceLicenseType.licenseTypeID),
				typeof(FSLicenseType.descr),
				typeof(FSGeoZone.geoZoneCD),
				typeof(FSGeoZone.descr),
			};
			fields.ForEach(f =>
			{
				appointmentsFields.Add(f);
			});

			return appointmentsFields;
		}


		public virtual List<Type> GetAppointmentFieldScopeFields()
		{
			List<Type> appointmentsFields = new List<Type>();
			var fields = new[] {
				typeof(Vendor.bAccountID),
				typeof(Vendor.acctCD),
				typeof(Vendor.acctName),
				typeof(Vendor.type),
				typeof(EPEmployee.departmentID),
				typeof(BranchAlias.branchCD),
				typeof(BranchAlias.acctName),
				typeof(FSTimeSlot.employeeID),
				typeof(FSTimeSlot.timeStart),
				typeof(FSTimeSlot.timeEnd),
				// FSAppointment
				typeof(SchedulerAppointment.appointmentID),
				typeof(SchedulerAppointment.srvOrdType),
				typeof(SchedulerAppointment.refNbr),
				typeof(SchedulerAppointment.scheduledDateTimeBegin),
				typeof(SchedulerAppointment.scheduledDateTimeEnd),
				typeof(SchedulerAppointment.status),
				typeof(SchedulerAppointment.mapLatitude),
				typeof(SchedulerAppointment.mapLongitude),
				typeof(SchedulerAppointment.confirmed),
				typeof(SchedulerAppointment.validatedByDispatcher),
				typeof(SchedulerAppointment.estimatedDurationTotal),
				typeof(SchedulerAppointment.staffCntr),
				typeof(SchedulerAppointment.docDesc),
				typeof(SchedulerAppointment.createdDateTime),
				typeof(SchedulerAppointment.locked),
				// FSAppointmentStatusColor
				typeof(SchedulerAppointment.bandColor),
				// FSServiceOrder
				typeof(SchedulerServiceOrder.srvOrdType),
				typeof(SchedulerServiceOrder.refNbr),
				typeof(SchedulerServiceOrder.sOID),
				typeof(SchedulerServiceOrder.status),
				typeof(SchedulerServiceOrder.estimatedDurationTotal),
				typeof(SchedulerServiceOrder.priority),
				typeof(SchedulerServiceOrder.severity),
				typeof(SchedulerServiceOrder.docDesc),
				typeof(SchedulerServiceOrder.sLAETA),
				typeof(SchedulerServiceOrder.docDesc),
				typeof(SchedulerServiceOrder.projectID),
				typeof(SchedulerServiceOrder.custPORefNbr),
				typeof(SchedulerServiceOrder.branchLocationCD),
				typeof(SchedulerServiceOrder.serviceContractRefNbr),
				typeof(SchedulerServiceOrder.waitingForParts),
				typeof(SchedulerServiceOrder.assignedEmpID),
				typeof(SchedulerServiceOrder.locationID),
				typeof(SchedulerServiceOrder.contactID),
				typeof(SchedulerServiceOrder.orderDate),
				typeof(SchedulerServiceOrder.roomID),
				// Customer
				typeof(SchedulerServiceOrder.customerAcctCD),
				typeof(SchedulerServiceOrder.customerAcctName),
				typeof(SchedulerServiceOrder.customerClassID),
				// Contact
				typeof(SchedulerServiceOrder.phone1),
				typeof(SchedulerServiceOrder.email),
				// FSAddress
				typeof(SchedulerServiceOrder.addressLine1),
				typeof(SchedulerServiceOrder.addressLine2),
				typeof(SchedulerServiceOrder.city),
				typeof(SchedulerServiceOrder.state),
				typeof(SchedulerServiceOrder.city),
				typeof(SchedulerServiceOrder.postalCode),
				typeof(SchedulerServiceOrder.countryID),
				typeof(SchedulerServiceOrder.fullAddress),
				// Branch
				typeof(SchedulerServiceOrder.branchCD),
				typeof(SchedulerServiceOrder.branchName),
				// FSBranchLocation
				typeof(SchedulerServiceOrder.branchLocationCD),
				typeof(SchedulerServiceOrder.branchLocationDescr),
				// FSProblem
				typeof(SchedulerServiceOrder.problemCD),
				typeof(SchedulerServiceOrder.problemDescr),

				typeof(FSAppointmentDet.inventoryID),
				typeof(FSAppointmentDet.SMequipmentID),
				typeof(InventoryItem.inventoryID),
				typeof(InventoryItem.itemClassID),
				typeof(FSEmployeeSkill.skillID),
				typeof(FSServiceSkill.skillID),
				typeof(FSSkill.isDriverSkill),
				typeof(FSServiceLicenseType.licenseTypeID),
				typeof(FSLicenseType.descr),
				typeof(SchedulerEmployeeLicenseType.licenseTypeID),
				typeof(SchedulerEmployeeLicenseType.descr),
				typeof(FSGeoZone.geoZoneCD),
				typeof(FSGeoZone.descr),
				typeof(SchedulerEmployeeInventoryItem.inventoryID),
				typeof(SchedulerEmployeeGeoZone.geoZoneID),
				typeof(SchedulerEmployeeGeoZone.geoZoneCD),
				typeof(SchedulerEmployeeGeoZone.descr),
			};
			fields.ForEach(f =>
			{
				appointmentsFields.Add(f);
			});

			return appointmentsFields;
		}

		private List<FSTimeSlot> GetVendorTimeSlots()
		{
			var fsSetupRow = Setup.SelectSingle();
			if (fsSetupRow is null || fsSetupRow.CalendarID is null || !DatesFilter.Current.DateBegin.HasValue)
			{
				return new List<FSTimeSlot>();
			}

			CSCalendar csCalendarRow = PXSelect<CSCalendar>.Search<CSCalendar.calendarID>(this, fsSetupRow.CalendarID);

			var timeSlots = new List<FSTimeSlot>();
			var periodStartDate = DatesFilter.Current.DateBegin.Value;
			var periodEndDate = DatesFilter.Current.DateEnd ?? periodStartDate.AddDays(1);

			while (periodStartDate < periodEndDate)
			{
				CSCalendarExceptions csCalendarExceptionsRow = PXSelect<CSCalendarExceptions>.
					Search<CSCalendarExceptions.calendarID, CSCalendarExceptions.date>(this, fsSetupRow.CalendarID, periodStartDate);

				if (csCalendarExceptionsRow != null)
				{
					if (csCalendarExceptionsRow.WorkDay == true)
					{
						var startDate = SetTime(periodStartDate, csCalendarExceptionsRow.StartTime);
						var endDate = SetTime(periodStartDate, csCalendarExceptionsRow.EndTime);

						timeSlots.Add(new FSTimeSlot
						{
							TimeStart = startDate,
							TimeEnd = endDate,
						});
					}
				}
				else
				{
					var workDay = (bool?)typeof(CSCalendar)
						.GetProperty($"{periodStartDate.ToString("ddd")}WorkDay")
						.GetValue(csCalendarRow, null);

					if (workDay == true)
					{
						var startTime = (DateTime?)typeof(CSCalendar)
							.GetProperty($"{periodStartDate.ToString("ddd")}StartTime")
							.GetValue(csCalendarRow, null);
						var endTime = (DateTime?)typeof(CSCalendar)
							.GetProperty($"{periodStartDate.ToString("ddd")}EndTime")
							.GetValue(csCalendarRow, null);

						var startDate = SetTime(periodStartDate, startTime);
						var endDate = SetTime(periodStartDate, endTime);

						timeSlots.Add(new FSTimeSlot
						{
							TimeStart = startDate,
							TimeEnd = endDate,
						});
					}
				}

				periodStartDate = periodStartDate.AddDays(1);
			}

			return timeSlots;
		}

		public virtual List<Type> GetTrackingHistoryFieldScopeFields()
		{
			List<Type> trackingFields = new List<Type>();
			var fields = new[] {
				typeof(EPEmployee.bAccountID),
				typeof(EPEmployee.userID),
				typeof(PX.SM.Users.pKID),
				typeof(PX.SM.Users.username),
				typeof(PX.SM.Users.fullName),
				typeof(PX.FS.FSGPSTrackingRequest.userName),
				typeof(PX.FS.FSGPSTrackingRequest.trackingID),
				typeof(PX.FS.FSGPSTrackingHistory.trackingID),
				typeof(PX.FS.FSGPSTrackingHistory.latitude),
				typeof(PX.FS.FSGPSTrackingHistory.longitude),
				typeof(PX.FS.FSGPSTrackingHistory.altitude),
				typeof(PX.FS.FSGPSTrackingHistory.executionDate),
			};
			fields.ForEach(f =>
			{
				trackingFields.Add(f);
			});

			return trackingFields;
		}

		private DateTime SetTime(DateTime date, DateTime? time)
		{
			if (time.HasValue)
			{
				return new DateTime(date.Year, date.Month, date.Day, time.Value.Hour, time.Value.Minute, time.Value.Second, time.Value.Millisecond);
			}

			return date;
		}
	}

	public class VendorComparer : IEqualityComparer<Vendor>
	{
		public bool Equals(Vendor x, Vendor y)
		{
			if (!x.BAccountID.HasValue || !x.BAccountID.HasValue)
				return false;

			return x.BAccountID.Value == y.BAccountID.Value;
		}

		public int GetHashCode(Vendor v)
		{
			if (v.BAccountID.HasValue)
			{
				return v.BAccountID.GetHashCode();
			}

			return 0;
		}
	}
}
