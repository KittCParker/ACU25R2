using CsvHelper;
using Newtonsoft.Json;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.GL;
using PX.Objects.GL.DAC;
using PX.Payroll;
using PX.Payroll.Data;
using PX.Payroll.Data.Vertex;
using PX.Payroll.Proxy;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using WSTaxType = PX.Payroll.Data.PRTaxType;

namespace PX.Objects.PR
{
	public class PRTaxMaintenance : PXGraph<PRTaxMaintenance>
	{
		public PRTaxMaintenance()
		{
			Taxes.AllowInsert = false;
			Taxes.AllowDelete = false;
			TaxAttributes.AllowInsert = false;
			TaxAttributes.AllowDelete = false;
			CompanyAttributes.AllowInsert = false;
			CompanyAttributes.AllowDelete = false;

			EntityTaxCodeAttribute.AllowDelete = false;
			EntityTaxCodeAttribute.AllowInsert = false;

			EntityCompanyTaxAttribute.AllowDelete = false;
			EntityCompanyTaxAttribute.AllowInsert = false;

#pragma warning disable CS0618 // Type or member is obsolete
			Employees.SetProcessDelegate(list => AssignEmployeeTaxes(list));
#pragma warning restore CS0618 // Type or member is obsolete
		}

		public override bool IsDirty
		{
			get
			{
				PXLongRunStatus status = PXLongOperation.GetStatus(this.UID);
				if (status == PXLongRunStatus.Completed || status == PXLongRunStatus.Aborted)
				{
					foreach (KeyValuePair<Type, PXCache> pair in Caches)
					{
						if (Views.Caches.Contains(pair.Key) && pair.Value.IsDirty)
						{
							return true;
						}
					}
				}
				return base.IsDirty;
			}
		}

		[InjectDependency]
		internal ICurrentUserInformationProvider CurrentUserInformationProvider { get; set; }

		#region Views
		// This dummy view needs to be declared above any view that contains PREmployee so that the Vendor cache, not the cache from derived
		// type PREmployee, is used in Vendor selectors.
		[PXHidden]
		[PXCopyPasteHiddenView]
		public PXSelect<Vendor> DummyVendor;

		public PXFilter<PRTaxMaintenanceFilter> Filter;

		public SelectFrom<PRTaxCode>.Where<PRTaxCode.isDeleted.IsEqual<False>>.View AllTaxes;

		public SelectFrom<PRTaxCode>.View AllTaxesIncludingSoftDeleted;

		public SelectFrom<PRTaxCode>
			.Where<PRTaxCode.countryID.IsEqual<PRTaxMaintenanceFilter.countryID.FromCurrent>
				.And<PRTaxCode.isDeleted.IsEqual<False>>>.View Taxes;

		public SelectFrom<PRTaxCode>
			.Where<PRTaxCode.taxID.IsEqual<PRTaxCode.taxID.FromCurrent>
				.And<PRTaxCode.isDeleted.IsEqual<False>>>.View CurrentTax;

		public PRAttributeDefinitionSelect<
			PRTaxCodeAttribute,
			SelectFrom<PRTaxCodeAttribute>
				.Where<PRTaxCodeAttribute.taxID.IsEqual<PRTaxCode.taxID.FromCurrent>>
				.OrderBy<PRTaxCodeAttribute.sortOrder.Asc, PRTaxCodeAttribute.description.Asc>,
			Payroll.Data.PRTax,
			Payroll.TaxTypeAttribute> TaxAttributes;

		public PREmployeeAttributeDefinitionSelect<
			PRCompanyTaxAttribute,
			SelectFrom<PRCompanyTaxAttribute>
				.Where<PRCompanyTaxAttribute.countryID.IsEqual<PRTaxMaintenanceFilter.countryID.FromCurrent>
					.And<PRTaxMaintenanceFilter.filterStates.FromCurrent.IsNotEqual<True>
						.Or<PRCompanyTaxAttribute.state.IsEqual<BQLLocationConstants.FederalUS>>
						.Or<PRCompanyTaxAttribute.state.IsEqual<BQLLocationConstants.FederalCAN>>
						.Or<PRCompanyTaxAttribute.taxesInState.IsNotNull>>>
				.OrderBy<PRCompanyTaxAttribute.state.Asc, PRCompanyTaxAttribute.sortOrder.Asc, PRCompanyTaxAttribute.description.Asc>,
			PRTaxMaintenanceFilter.filterStates,
			PRTaxMaintenanceFilter.countryID,
			PRTaxCode,
			SelectFrom<PRTaxCode>.Where<PRTaxCode.countryID.IsEqual<PRTaxMaintenanceFilter.countryID.FromCurrent>
				.And<PRTaxCode.isDeleted.IsEqual<False>>>,
			PRTaxCode.taxState> CompanyAttributes;

		public SelectFrom<PRCompanyTaxAttribute>
			.LeftJoin<PRTaxCode>.On<PRTaxCode.taxState.IsEqual<PRCompanyTaxAttribute.state>
				.And<PRTaxCode.isDeleted.IsEqual<False>>>
			.Where<Brackets<PRTaxMaintenanceFilter.filterStates.FromCurrent.IsNotEqual<True>
					.Or<PRCompanyTaxAttribute.state.IsEqual<BQLLocationConstants.FederalUS>>
					.Or<PRCompanyTaxAttribute.state.IsEqual<BQLLocationConstants.FederalCAN>>
					.Or<PRTaxCode.taxID.IsNotNull>>
				.And<PRTaxCode.isDeleted.IsEqual<False>>
				.And<PRCompanyTaxAttribute.countryID.IsEqual<PRTaxMaintenanceFilter.countryID.FromCurrent>>>.View FilteredCompanyAttributes;

		public SelectFrom<Address>
			.LeftJoin<PRLocation>.On<PRLocation.addressID.IsEqual<Address.addressID>>
			.LeftJoin<PREmployee>.On<PREmployee.defAddressID.IsEqual<Address.addressID>>
			.Where<PRLocation.isActive.IsEqual<True>
				.Or<PREmployee.activeInPayroll.IsEqual<True>>>.View Addresses;

		public SelectFrom<Address>
			.LeftJoin<PRLocation>.On<PRLocation.addressID.IsEqual<Address.addressID>>
			.LeftJoin<PREmployee>.On<PREmployee.defAddressID.IsEqual<Address.addressID>>
			.LeftJoin<PREmployeeWorkLocation>.On<PREmployeeWorkLocation.locationID.IsEqual<PRLocation.locationID>>
			.LeftJoin<PREmployeeClassWorkLocation>.On<PREmployeeClassWorkLocation.locationID.IsEqual<PRLocation.locationID>>
			.Where<Address.countryID.IsEqual<BQLLocationConstants.CountryCAN>
				.And<PRLocation.isActive.IsEqual<True>
					.Or<PREmployee.activeInPayroll.IsEqual<True>>>>
			.AggregateTo<GroupBy<Address.addressID>>.View CanadaTaxableAddresses;

		public InvokablePXProcessing<PREmployee,
			Where<PREmployee.countryID.IsEqual<PRTaxMaintenanceFilter.countryID.FromCurrent>>> Employees;

		public SelectFrom<PREarningTypeDetail>
			.Where<PREarningTypeDetail.taxID.IsEqual<P.AsInt>
				.And<PREarningTypeDetail.countryID.IsEqual<P.AsString>>>.View EarningTypeDetails;

		public SelectFrom<PRDeductCodeDetail>
			.InnerJoin<PRDeductCode>.On<PRDeductCode.codeID.IsEqual<PRDeductCodeDetail.codeID>>
			.Where<PRDeductCodeDetail.taxID.IsEqual<P.AsInt>
				.And<PRDeductCode.countryID.IsEqual<P.AsString>>>.View DeductCodeDetails;

		public PXSetup<PRSetup> Setup;
		public class SetupValidation : PRSetupValidation<PRTaxMaintenance> { }

		public SelectFrom<PREntityTaxCodeAttribute>
			.Where<PREntityTaxCodeAttribute.taxID.IsEqual<PRTaxCodeAttribute.taxID.FromCurrent>
				.And<PREntityTaxCodeAttribute.settingName.IsEqual<PRTaxCodeAttribute.settingName.FromCurrent>>>.View EntityTaxCodeAttribute;

		public SelectFrom<PREntityCompanyTaxAttribute>
			.Where<PREntityCompanyTaxAttribute.settingName.IsEqual<PRCompanyTaxAttribute.settingName.FromCurrent>>.View EntityCompanyTaxAttribute;

		public SelectFrom<PREmployeeAttribute>.View EmployeeAttribute;

		public SelectFrom<PREmployeeTaxAttribute>.View EmployeeTaxAttribute;

		public SelectFrom<PRTaxRegistrationAttribute>
			.Where<PRTaxRegistrationAttribute.taxID.IsEqual<PRTaxCodeAttribute.taxID.FromCurrent>
				.And<PRTaxRegistrationAttribute.settingName.IsEqual<PRTaxCodeAttribute.settingName.FromCurrent>>>.View TaxRegistrationAttribute;

		#endregion Views

		#region Data view delegates

		public virtual IEnumerable taxes()
		{
			UpdateTaxesCustomInfo customInfo = PXLongOperation.GetCustomInfoPersistent(this.UID) as UpdateTaxesCustomInfo;
			PXLongOperation.RemoveCustomInfoPersistent(this.UID);
			bool taxesCached = Taxes.Cache.Cached.Any_();
			List<object> taxList = new PXView(this, false, Taxes.View.BqlSelect).SelectMulti();
			if (!taxesCached || customInfo?.ValidateTaxesNeeded == true)
			{
				ValidateTaxAttributes(taxList.Select(x => (PRTaxCode)x).ToList());
				if (customInfo != null)
				{
					customInfo.ValidateTaxesNeeded = false;
				}
			}

			if (customInfo?.NewTaxes.Any() == true)
			{
				customInfo.NewTaxes.ForEach(x =>
				{
					AdjustTaxCDForDuplicate(x);
					x = Taxes.Insert(x);
					taxList.Add(x);
				});
				ValidateTaxAttributes(Taxes.Cache.Inserted.Cast<PRTaxCode>().ToList());
			}

			if (customInfo?.UpdatedTaxes.Any() == true)
			{
				customInfo.UpdatedTaxes.ForEach(x => Taxes.Update(x));
				ValidateTaxAttributes(Taxes.Cache.Updated.Cast<PRTaxCode>().ToList());
			}

			return taxList;
		}

		public virtual IEnumerable entityTaxCodeAttribute()
		{
			PRTaxCodeAttribute currentTaxAttribute = TaxAttributes.Current;

			if (currentTaxAttribute != null)
			{
				if (currentTaxAttribute.SettingLevel == SettingLevel.Company)
				{
					foreach (var org in CurrentUserInformationProvider.GetOrganizations())
					{
						PREntityTaxCodeAttribute entityTaxCodeAttribute = GetEntityTaxCodeAttribute(currentTaxAttribute.TaxID, org.BAccountID, currentTaxAttribute.SettingName);

						if (entityTaxCodeAttribute == null)
						{
							PREntityTaxCodeAttribute row = new PREntityTaxCodeAttribute
							{
								TaxID = currentTaxAttribute.TaxID,
								SettingName = currentTaxAttribute.SettingName,
								EntityID = org.BAccountID,
								EntityType = SettingLevel.Company,
								OrganizationCD = org.OrganizationCD,
								OrganizationName = org.OrganizationName,
								Value = currentTaxAttribute.Value
							};

							EntityTaxCodeAttribute.Insert(row);

							yield return row;
						}
						else
						{
							// populate unbound fields
							entityTaxCodeAttribute.OrganizationCD = org.OrganizationCD;
							entityTaxCodeAttribute.OrganizationName = org.OrganizationName;

							yield return entityTaxCodeAttribute;
						}
					}
				}
				else if (currentTaxAttribute.SettingLevel == SettingLevel.Branch)
				{
					foreach (Branch branch in SelectFrom<Branch>.View.Select(this))
					{
						Organization organization = Organization.PK.Find(this, branch?.OrganizationID);

						if (!CurrentUserHasRoleAccess(branch.RoleName) || organization.OrganizationType == OrganizationTypes.WithoutBranches)
						{
							continue;
						}

						PREntityTaxCodeAttribute entityTaxCodeAttribute = GetEntityTaxCodeAttribute(currentTaxAttribute.TaxID, branch.BAccountID, currentTaxAttribute.SettingName);

						if (entityTaxCodeAttribute == null)
						{
							PREntityTaxCodeAttribute row = new PREntityTaxCodeAttribute
							{
								TaxID = currentTaxAttribute.TaxID,
								SettingName = currentTaxAttribute.SettingName,
								EntityID = branch.BAccountID,
								EntityType = SettingLevel.Branch,
								BranchCD = branch.BranchCD,
								BranchName = branch.AcctName,
								Value = currentTaxAttribute.Value
							};

							EntityTaxCodeAttribute.Insert(row);

							yield return row;
						}
						else
						{
							// populate unbound fields
							entityTaxCodeAttribute.BranchCD = branch.BranchCD;
							entityTaxCodeAttribute.BranchName = branch.AcctName;

							yield return entityTaxCodeAttribute;
						}
					}
				}
				else if (currentTaxAttribute.SettingLevel == SettingLevel.Employee)
				{
					foreach (PREmployee employee in SelectFrom<PREmployee>.View.Select(this))
					{
						PREntityTaxCodeAttribute entityTaxCodeAttribute = GetEntityTaxCodeAttribute(currentTaxAttribute.TaxID, employee.BAccountID, currentTaxAttribute.SettingName);

						Branch branch = SelectFrom<Branch>
							.Where<Branch.bAccountID.IsEqual<P.AsInt>>.View.Select(this, employee.ParentBAccountID).TopFirst;

						Organization organization = Organization.PK.Find(this, branch?.OrganizationID);

						if (!CurrentUserHasRoleAccess(organization.RoleName))
						{
							continue;
						}

						if (entityTaxCodeAttribute == null)
						{
							PREntityTaxCodeAttribute row = new PREntityTaxCodeAttribute
							{
								TaxID = currentTaxAttribute.TaxID,
								SettingName = currentTaxAttribute.SettingName,
								EntityID = employee.BAccountID,
								EntityType = SettingLevel.Employee,
								EmployeeCD = employee.AcctCD,
								EmployeeName = employee.AcctName,
								Branch = branch.BranchCD,
								Company = organization.OrganizationCD,
								Value = currentTaxAttribute.Value
							};

							EntityTaxCodeAttribute.Insert(row);

							yield return row;
						}
						else
						{
							// populate unbound fields
							entityTaxCodeAttribute.EmployeeCD = employee.AcctCD;
							entityTaxCodeAttribute.EmployeeName = employee.AcctName;
							entityTaxCodeAttribute.Company = organization.OrganizationCD;
							entityTaxCodeAttribute.Branch = branch.BranchCD;

							yield return entityTaxCodeAttribute;
						}
					}
				}
			}
		}

		public virtual IEnumerable entityCompanyTaxAttribute()
		{
			PRCompanyTaxAttribute currentCompanyAttribute = CompanyAttributes.Current;

			if (currentCompanyAttribute != null)
			{
				if (currentCompanyAttribute.SettingLevel == SettingLevel.Company)
				{
					foreach (var org in CurrentUserInformationProvider.GetOrganizations())
					{
						PREntityCompanyTaxAttribute entityCompanyTaxAttribute = GetEntityCompanyTaxAttribute(org.BAccountID, currentCompanyAttribute.SettingName);

						if (entityCompanyTaxAttribute == null)
						{
							PREntityCompanyTaxAttribute row = new PREntityCompanyTaxAttribute
							{
								SettingName = currentCompanyAttribute.SettingName,
								EntityID = org.BAccountID,
								EntityType = SettingLevel.Company,
								OrganizationCD = org.OrganizationCD,
								OrganizationName = org.OrganizationName,
								Value = currentCompanyAttribute.Value
							};

							EntityCompanyTaxAttribute.Insert(row);

							yield return row;
						}
						else
						{
							// populate unbound fields
							entityCompanyTaxAttribute.OrganizationCD = org.OrganizationCD;
							entityCompanyTaxAttribute.OrganizationName = org.OrganizationName;

							yield return entityCompanyTaxAttribute;
						}
					}
				}
				else if (currentCompanyAttribute.SettingLevel == SettingLevel.Branch)
				{
					foreach (Branch branch in SelectFrom<Branch>.View.Select(this))
					{
						Organization organization = Organization.PK.Find(this, branch?.OrganizationID);

						if (!CurrentUserHasRoleAccess(branch.RoleName) || organization.OrganizationType == OrganizationTypes.WithoutBranches)
						{
							continue;
						}

						PREntityCompanyTaxAttribute entityCompanyTaxAttribute = GetEntityCompanyTaxAttribute(branch.BAccountID, currentCompanyAttribute.SettingName);

						if (entityCompanyTaxAttribute == null)
						{
							PREntityCompanyTaxAttribute row = new PREntityCompanyTaxAttribute
							{
								SettingName = currentCompanyAttribute.SettingName,
								EntityID = branch.BAccountID,
								EntityType = SettingLevel.Branch,
								BranchCD = branch.BranchCD,
								BranchName = branch.AcctName,
								Value = currentCompanyAttribute.Value
							};

							EntityCompanyTaxAttribute.Insert(row);

							yield return row;
						}
						else
						{
							// populate unbound fields
							entityCompanyTaxAttribute.BranchCD = branch.BranchCD;
							entityCompanyTaxAttribute.BranchName = branch.AcctName;

							yield return entityCompanyTaxAttribute;
						}
					}
				}
				else if (currentCompanyAttribute.SettingLevel == SettingLevel.Employee)
				{
					foreach (PREmployee employee in SelectFrom<PREmployee>.View.Select(this))
					{
						PREntityCompanyTaxAttribute entityCompanyTaxAttribute = GetEntityCompanyTaxAttribute(employee.BAccountID, currentCompanyAttribute.SettingName);

						Branch branch = SelectFrom<Branch>
							.Where<Branch.bAccountID.IsEqual<P.AsInt>>.View.Select(this, employee.ParentBAccountID).TopFirst;

						Organization organization = Organization.PK.Find(this, branch?.OrganizationID);

						if (!CurrentUserHasRoleAccess(organization.RoleName))
						{
							continue;
						}

						if (entityCompanyTaxAttribute == null)
						{
							PREntityCompanyTaxAttribute row = new PREntityCompanyTaxAttribute
							{
								SettingName = currentCompanyAttribute.SettingName,
								EntityID = employee.BAccountID,
								EntityType = SettingLevel.Employee,
								EmployeeCD = employee.AcctCD,
								EmployeeName = employee.AcctName,
								Branch = branch.BranchCD,
								Company = organization.OrganizationCD,
								Value = currentCompanyAttribute.Value
							};

							EntityCompanyTaxAttribute.Insert(row);

							yield return row;
						}
						else
						{
							// populate unbound fields
							entityCompanyTaxAttribute.EmployeeCD = employee.AcctCD;
							entityCompanyTaxAttribute.EmployeeName = employee.AcctName;
							entityCompanyTaxAttribute.Company = organization.OrganizationCD;
							entityCompanyTaxAttribute.Branch = branch.BranchCD;

							yield return entityCompanyTaxAttribute;
						}
					}
				}
			}
		}

		#endregion

		#region Actions
		public PXSave<PRTaxMaintenanceFilter> Save;
		public PXCancel<PRTaxMaintenanceFilter> Cancel;

		public PXAction<PRTaxMaintenanceFilter> UpdateTaxes;
		[PXUIField(DisplayName = "Update Taxes", MapEnableRights = PXCacheRights.Update, MapViewRights = PXCacheRights.Update)]
		[PXButton]
		public virtual IEnumerable updateTaxes(PXAdapter adapter)
		{
			TaxLocationHelpers.ValidateEmployeeAddresses(this, Addresses.Select().FirstTableItems.ToList());

			// Acuminator disable once PX1008 LongOperationDelegateSynchronousExecution [updateTaxes has always been called as such, need to pass full tax location code]
			PXLongOperation.StartOperation(this, delegate ()
			{
				List<PRTaxCode> newTaxes = new List<PRTaxCode>();
				List<PRTaxCode> updatedTaxes = new List<PRTaxCode>();
				BackgroundTaxDataUpdate backgroundUpdateGraph = CreateInstance<BackgroundTaxDataUpdate>();

				if (PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>())
				{
					TaxLocationHelpers.UpdateAddressLocationCodes(Addresses.Select().FirstTableItems.ToList());
					Addresses.Cache.Clear();
					PRWebServiceRestClient restClient = new PRWebServiceRestClient();
					List<WSTaxType> applicableTaxes = restClient.GetTaxList(
						LocationConstants.CanadaCountryCode,
						CanadaTaxableAddresses.Select().FirstTableItems.Select(x => new PRLocationCode() { TaxLocationCode = x.TaxLocationCode, TaxLocationCodeFull = x.TaxLocationCodeFull })).ToList();
					backgroundUpdateGraph.UpdateCanadaBackgroundData(applicableTaxes);
					backgroundUpdateGraph.Actions.PressSave();
					CreateTaxes(applicableTaxes, out newTaxes, out updatedTaxes);
				}
				else
				{
					PXPayrollAssemblyScope.UpdateTaxDefinition();
					CreateTaxesForAllUSLocations(out newTaxes, out updatedTaxes);
					backgroundUpdateGraph.UpdateUSBackgroundData();
					backgroundUpdateGraph.Actions.PressSave();
				}

				UpdateEarningTypeTaxability();
				UpdateDeductionCodeTaxability();

				RemoveDeprecatedRecords();

				PXLongOperation.SetCustomInfoPersistent(new UpdateTaxesCustomInfo(newTaxes, updatedTaxes));
			});

			return adapter.Get();
		}

		public PXAction<PRTaxMaintenanceFilter> AssignTaxesToEmployees;
		[PXUIField(DisplayName = "Assign Taxes to Employees", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Delete)]
		[PXProcessButton]
		public virtual IEnumerable assignTaxesToEmployees(PXAdapter adapter)
		{
			PXLongOperation.ClearStatus(this.UID);
			return Employees.Invoke(adapter);
		}

		public PXAction<PRTaxCode> ViewTaxDetails;
		[PXUIField(DisplayName = "Tax Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable viewTaxDetails(PXAdapter adapter)
		{
			CurrentTax.AskExt();
			return adapter.Get();
		}

		public PXAction<PRTaxCodeAttribute> ConfigureTaxSettings;
		[PXUIField(DisplayName = "Configure Tax Settings", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable configureTaxSettings(PXAdapter adapter)
		{
			var currentTaxAttribute = TaxAttributes.Current;

			if (currentTaxAttribute.SettingLevel == SettingLevel.Company ||
				currentTaxAttribute.SettingLevel == SettingLevel.Branch ||
				currentTaxAttribute.SettingLevel == SettingLevel.Employee)
			{
				if (EntityTaxCodeAttribute.AskExt() == WebDialogResult.OK)
				{
					this.Actions.PressSave();
				}
			}
			else if (currentTaxAttribute.SettingLevel == SettingLevel.Fein)
			{
				if (TaxRegistrationAttribute.AskExt() == WebDialogResult.OK)
				{
					this.Actions.PressSave();
				}
			}

			return adapter.Get();
		}

		public PXAction<PRTaxCodeAttribute> ConfigureCompanyTaxSettings;
		[PXUIField(DisplayName = "Configure Tax Settings", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual IEnumerable configureCompanyTaxSettings(PXAdapter adapter)
		{
			var currentCompanyAttribute = CompanyAttributes.Current;

			if (currentCompanyAttribute.SettingLevel == SettingLevel.Company ||
				currentCompanyAttribute.SettingLevel == SettingLevel.Branch ||
				currentCompanyAttribute.SettingLevel == SettingLevel.Employee)
			{
				if (EntityCompanyTaxAttribute.AskExt() == WebDialogResult.OK)
				{
					this.Actions.PressSave();
				}
			}

			return adapter.Get();
		}

		#endregion Actions

		#region Events

		protected virtual void _(Events.FieldUpdated<PRTaxCodeAttribute, PRTaxCodeAttribute.fEINDisplaySetting> e)
		{
			if (e.Row == null)
			{
				return;
			}

			if (e.NewValue != null && (int)e.NewValue == (int)FEINDisplayMode.FEINOnly)
			{
				e.Cache.SetValue<PRTaxCodeAttribute.settingLevel>(e.Row, SettingLevel.Fein);
			}
		}

		public virtual void _(Events.RowSelected<PRTaxMaintenanceFilter> e)
		{
			AssignTaxesToEmployees.SetEnabled(!Taxes.Cache.Inserted.Any_() && !TaxAttributes.Cache.IsDirty && !CompanyAttributes.Cache.IsDirty);
		}

		public virtual void _(Events.RowSelected<PRTaxCode> e)
		{
			if (e.Row == null)
			{
				return;
			}

			SetTaxCodeError(e.Cache, e.Row);
		}

		protected virtual void _(Events.RowSelected<PRTaxCodeAttribute> e)
		{
			if (e.Row == null)
			{
				return;
			}

			if (e.Row.IsTaxAgency == true)
			{
				PXUIFieldAttribute.SetEnabled<PRTaxCodeAttribute.value>(e.Cache, e.Row, false);
			}

			if (e.Row.SettingLevel == SettingLevel.Fein)
			{
				PXCache cache = this.Caches<PRTaxRegistrationAttribute>();

				bool isTaxAgency = TaxAttributes.Current.IsTaxAgency.Value;

				PXUIFieldAttribute.SetVisible<PRTaxRegistrationAttribute.value>(cache, null, !isTaxAgency);
				PXUIFieldAttribute.SetVisible<PRTaxRegistrationAttribute.vendorID>(cache, null, isTaxAgency);
			}

			FEINDisplayMode displayMode = e.Row.FEINDisplaySetting != null ? (FEINDisplayMode)e.Row.FEINDisplaySetting : FEINDisplayMode.None;

			PXStringListAttribute.SetList<PRTaxCodeAttribute.settingLevel>(e.Cache, e.Row, GetSettingLevelValuesAndLabels(displayMode));
		}

		protected virtual void _(Events.RowSelected<PRCompanyTaxAttribute> e)
		{
			if (e.Row == null)
			{
				return;
			}

			PXStringListAttribute.SetList<PRCompanyTaxAttribute.settingLevel>(e.Cache, e.Row, GetSettingLevelValuesAndLabels(FEINDisplayMode.None));
		}

		protected virtual void _(Events.RowSelected<PREntityTaxCodeAttribute> e)
		{
			if (e.Row == null || TaxAttributes.Current == null)
			{
				return;
			}

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.organizationCD>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Company);
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.organizationCD>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Company ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.organizationName>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Company);
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.organizationName>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Company ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.branchCD>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Branch);
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.branchCD>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Branch ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.branchName>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Branch);
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.branchName>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Branch ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.employeeCD>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Employee);
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.employeeCD>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Employee ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.employeeName>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Employee);
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.employeeName>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Employee ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.branch>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Employee && PXAccess.FeatureInstalled<FeaturesSet.branch>());
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.branch>(e.Cache, null, (TaxAttributes.Current.SettingLevel == SettingLevel.Employee && PXAccess.FeatureInstalled<FeaturesSet.branch>()) ?
				PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityTaxCodeAttribute.company>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Employee);
			PXUIFieldAttribute.SetVisibility<PREntityTaxCodeAttribute.company>(e.Cache, null, TaxAttributes.Current.SettingLevel == SettingLevel.Employee ? PXUIVisibility.Visible : PXUIVisibility.Invisible);
		}

		protected virtual void _(Events.RowSelected<PREntityCompanyTaxAttribute> e)
		{
			if (e.Row == null || CompanyAttributes.Current == null)
			{
				return;
			}

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.organizationCD>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Company);
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.organizationCD>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Company ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.organizationName>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Company);
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.organizationName>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Company ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.branchCD>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Branch);
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.branchCD>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Branch ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.branchName>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Branch);
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.branchName>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Branch ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.employeeCD>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Employee);
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.employeeCD>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Employee ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.employeeName>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Employee);
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.employeeName>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Employee ? PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.branch>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Employee && PXAccess.FeatureInstalled<FeaturesSet.branch>());
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.branch>(e.Cache, null, (CompanyAttributes.Current.SettingLevel == SettingLevel.Employee && PXAccess.FeatureInstalled<FeaturesSet.branch>()) ?
				PXUIVisibility.Visible : PXUIVisibility.Invisible);

			PXUIFieldAttribute.SetVisible<PREntityCompanyTaxAttribute.company>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Employee);
			PXUIFieldAttribute.SetVisibility<PREntityCompanyTaxAttribute.company>(e.Cache, null, CompanyAttributes.Current.SettingLevel == SettingLevel.Employee ? PXUIVisibility.Visible : PXUIVisibility.Invisible);
		}

		protected virtual void _(Events.RowUpdated<PREntityTaxCodeAttribute> e)
		{
			if (e.Row == null)
			{
				return;
			}

			PRTaxCodeAttribute taxCodeAttribute = TaxAttributes.Current;

			if (taxCodeAttribute.SettingLevel == SettingLevel.Company)
			{
				Organization organization = SelectFrom<Organization>
					.Where<Organization.bAccountID.IsEqual<P.AsInt>>.View.Select(this, e.Row.EntityID).TopFirst;

				// populate unbound fields
				e.Row.OrganizationCD = organization.OrganizationCD;
				e.Row.OrganizationName = organization.OrganizationName;
			}
			else if (taxCodeAttribute.SettingLevel == SettingLevel.Branch)
			{
				Branch branch = SelectFrom<Branch>
						.Where<Branch.bAccountID.IsEqual<P.AsInt>>.View.Select(this, e.Row.EntityID).TopFirst;

				// populate unbound fields
				e.Row.BranchCD = branch.BranchCD;
				e.Row.BranchName = branch.AcctName;
			}
			else if (taxCodeAttribute.SettingLevel == SettingLevel.Employee)
			{
				PREmployee employee = (PREmployee)SelectFrom<PREmployee>.Where<PREmployee.bAccountID.IsEqual<P.AsInt>>.View.Select(this, e.Row.EntityID);

				Branch branch = SelectFrom<Branch>
						.Where<Branch.bAccountID.IsEqual<P.AsInt>>.View.Select(this, employee.ParentBAccountID).TopFirst;

				Organization organization = Organization.PK.Find(this, branch?.OrganizationID);

				// populate unbound fields
				e.Row.EmployeeCD = employee.AcctCD;
				e.Row.EmployeeName = employee.AcctName;
				e.Row.Company = organization.OrganizationCD;
				e.Row.Branch = branch.BranchCD;
			}
		}

		protected virtual void _(Events.RowUpdated<PREntityCompanyTaxAttribute> e)
		{
			if (e.Row == null)
			{
				return;
			}

			PRCompanyTaxAttribute companyTaxAttribute = CompanyAttributes.Current;

			if (companyTaxAttribute.SettingLevel == SettingLevel.Company)
			{
				Organization organization = SelectFrom<Organization>
					.Where<Organization.bAccountID.IsEqual<P.AsInt>>.View.Select(this, e.Row.EntityID).TopFirst;

				// populate unbound fields
				e.Row.OrganizationCD = organization.OrganizationCD;
				e.Row.OrganizationName = organization.OrganizationName;
			}
			else if (companyTaxAttribute.SettingLevel == SettingLevel.Branch)
			{
				Branch branch = SelectFrom<Branch>
						.Where<Branch.bAccountID.IsEqual<P.AsInt>>.View.Select(this, e.Row.EntityID).TopFirst;

				// populate unbound fields
				e.Row.BranchCD = branch.BranchCD;
				e.Row.BranchName = branch.AcctName;
			}
			else if (companyTaxAttribute.SettingLevel == SettingLevel.Employee)
			{
				PREmployee employee = (PREmployee)SelectFrom<PREmployee>.Where<PREmployee.bAccountID.IsEqual<P.AsInt>>.View.Select(this, e.Row.EntityID);

				Branch branch = SelectFrom<Branch>
						.Where<Branch.bAccountID.IsEqual<P.AsInt>>.View.Select(this, employee.ParentBAccountID).TopFirst;

				Organization organization = Organization.PK.Find(this, branch?.OrganizationID);

				// populate unbound fields
				e.Row.EmployeeCD = employee.AcctCD;
				e.Row.EmployeeName = employee.AcctName;
				e.Row.Company = organization.OrganizationCD;
				e.Row.Branch = branch.BranchCD;
			}
		}

		protected virtual void _(Events.FieldSelecting<PREntityTaxCodeAttribute, PREntityTaxCodeAttribute.value> e)
		{
			PREntityTaxCodeAttribute row = e.Row;

			if (row == null)
			{
				return;
			}

			PRTaxCodeAttribute currentTaxCodeAttribute = TaxAttributes.Current;
			SetFieldStateForTaxCodeAttributeProjection(e.Cache, e.Args, currentTaxCodeAttribute);
		}

		protected virtual void _(Events.FieldSelecting<PREntityCompanyTaxAttribute, PREntityCompanyTaxAttribute.value> e)
		{
			PREntityCompanyTaxAttribute row = e.Row;

			if (row == null)
			{
				return;
			}

			PRCompanyTaxAttribute currentCompanyAttribute = CompanyAttributes.Current;
			SetFieldStateForCompanyTaxAttributeProjection(e.Cache, e.Args, currentCompanyAttribute);
		}

		protected virtual void _(Events.FieldSelecting<PRTaxRegistrationAttribute, PRTaxRegistrationAttribute.value> e)
		{
			PRTaxRegistrationAttribute row = e.Row;

			if (row == null)
			{
				return;
			}

			PRTaxCodeAttribute currentTaxCodeAttribute = TaxAttributes.Current;

			if (currentTaxCodeAttribute.SettingLevel == SettingLevel.Fein)
			{
				ISettingDefinition settingDefinition = TaxAttributes.GetSettingDefinition(currentTaxCodeAttribute.SettingName);
				ISettingFieldDefinition settingFieldDefinition = TaxAttributes.GetSettingFieldDefinition(currentTaxCodeAttribute.SettingName);

				SetFieldStateBasedOnControlType(e.Cache, e.Args, settingDefinition, settingFieldDefinition, currentTaxCodeAttribute.Required);
			}
		}

		protected virtual void _(Events.FieldUpdating<PREntityTaxCodeAttribute, PREntityTaxCodeAttribute.value> e)
		{
			if (e.NewValue == null)
			{
				PRTaxCodeAttribute currentTaxCodeAttribute = TaxAttributes.Current;

				if (currentTaxCodeAttribute.Required == true)
				{
					e.NewValue = currentTaxCodeAttribute.Value;
					e.Cache.SetValue<PREntityTaxCodeAttribute.value>(e.Row, e.NewValue);
				}
			}
		}

		protected virtual void _(Events.FieldUpdating<PREntityCompanyTaxAttribute, PREntityCompanyTaxAttribute.value> e)
		{
			if (e.NewValue == null)
			{
				PRCompanyTaxAttribute currentCompanyAttribute = CompanyAttributes.Current;

				if (currentCompanyAttribute.Required == true)
				{
					e.NewValue = currentCompanyAttribute.Value;
					e.Cache.SetValue<PREntityCompanyTaxAttribute.value>(e.Row, e.NewValue);
				}
			}
		}

		protected virtual void _(Events.FieldUpdating<PRTaxCodeAttribute, PRTaxCodeAttribute.settingLevel> e)
		{
			if (e.Row == null || e.OldValue == null)
			{
				return;
			}

			if (TaxAttributes.View.Ask(null, Messages.ChangeSettingLevel, Messages.ConfirmSettingLevelChange, MessageButtons.YesNo, null, MessageIcon.Question) != WebDialogResult.Yes)
			{
				e.NewValue = e.OldValue;
				e.Cancel = true;
				return;
			}
		}

		protected virtual void _(Events.FieldUpdating<PRTaxCodeAttribute, PRTaxCodeAttribute.value> e)
		{
			if (e.Row == null || TaxAttributes.Current == null || TaxAttributes.Current.SettingLevel == SettingLevel.Global)
			{
				return;
			}

			var newValue = e.NewValue;
			string header = newValue == null ? Messages.ClearDefaultValue : Messages.UpdateDefaultValue;
			string message = newValue == null ? Messages.ClearSubEntitiesDefaultValue : Messages.ApplyDefaultValueToSubEntities;

			if (TaxAttributes.View.Ask(null, header, message, MessageButtons.YesNo, null, MessageIcon.Question) != WebDialogResult.Yes)
			{
				e.NewValue = e.OldValue;
				e.Cancel = true;
				return;
			}
		}

		protected virtual void _(Events.FieldUpdating<PRCompanyTaxAttribute, PRCompanyTaxAttribute.settingLevel> e)
		{
			if (e.Row == null || e.OldValue == null)
			{
				return;
			}
			
			if (CompanyAttributes.View.Ask(null, Messages.ChangeSettingLevel, Messages.ConfirmSettingLevelChange, MessageButtons.YesNo, null, MessageIcon.Question) != WebDialogResult.Yes)
			{
				e.NewValue = e.OldValue;
				e.Cancel = true;
				return;
			}
		}

		protected virtual void _(Events.FieldUpdating<PRCompanyTaxAttribute, PRCompanyTaxAttribute.value> e)
		{
			if (e.Row == null || CompanyAttributes.Current == null || CompanyAttributes.Current.SettingLevel == SettingLevel.Global)
			{
				return;
			}

			var newValue = e.NewValue;
			string header = newValue == null ? Messages.ClearDefaultValue : Messages.UpdateDefaultValue;
			string message = newValue == null ? Messages.ClearSubEntitiesDefaultValue : Messages.ApplyDefaultValueToSubEntities;

			if (CompanyAttributes.View.Ask(null, header, message, MessageButtons.YesNo, null, MessageIcon.Question) != WebDialogResult.Yes)
			{
				e.NewValue = e.OldValue;
				e.Cancel = true;
				return;
			}
		}

		protected virtual void _(Events.FieldUpdated<PRTaxCodeAttribute, PRTaxCodeAttribute.settingLevel> e)
		{
			if (e.Row == null || (string)e.NewValue == SettingLevel.Global)
			{
				return;
			}

			PRTaxCodeAttribute currentTaxCode = SelectFrom<PRTaxCodeAttribute>
				.Where<PRTaxCodeAttribute.settingName.IsEqual<@P.AsString>
					.And<PRTaxCodeAttribute.taxID.IsEqual<@P.AsInt>>>
				.View.ReadOnly.Select(this, e.Row.SettingName, e.Row.TaxID);

			if (currentTaxCode != null)
			{
				PopulateTaxCodeEntities((string)e.NewValue);
			}
		}

		protected virtual void _(Events.FieldUpdated<PRTaxCodeAttribute, PRTaxCodeAttribute.value> e)
		{
			if (e.Row == null || TaxAttributes.Current == null || TaxAttributes.Current.SettingLevel == SettingLevel.Global || e.OldValue == e.NewValue)
			{
				return;
			}

			PopulateTaxCodeEntities(TaxAttributes.Current.SettingLevel);
		}

		protected virtual void _(Events.FieldSelecting<PRTaxCodeAttribute, PRTaxCodeAttribute.settingLevelEnabled> e)
		{
			if (e.Row == null)
			{
				return;
			}

			e.ReturnValue = e.Row.SettingLevel != SettingLevel.Global;
		}

		protected virtual void _(Events.FieldUpdated<PRCompanyTaxAttribute, PRCompanyTaxAttribute.settingLevel> e)
		{
			if (e.Row == null || (string)e.NewValue == SettingLevel.Global)
			{
				return;
			}

			PRCompanyTaxAttribute currentCompanyTax = SelectFrom<PRCompanyTaxAttribute>
				.Where<PRCompanyTaxAttribute.settingName.IsEqual<@P.AsString>>
				.View.ReadOnly.Select(this, e.Row.SettingName);

			if (currentCompanyTax != null)
			{
				PopulateCompanyTaxEntities((string)e.NewValue);
			}
		}

		protected virtual void _(Events.FieldUpdated<PRCompanyTaxAttribute, PRCompanyTaxAttribute.value> e)
		{
			if (e.Row == null || CompanyAttributes.Current == null || CompanyAttributes.Current.SettingLevel == SettingLevel.Global || Equals(e.OldValue, e.NewValue))
			{
				return;
			}

			PopulateCompanyTaxEntities(CompanyAttributes.Current.SettingLevel);
		}

		protected virtual void _(Events.FieldUpdated<PREntityTaxCodeAttribute, PREntityTaxCodeAttribute.value> e)
		{
			PREntityTaxCodeAttribute row = e.Row;

			if (row == null || e.NewValue == e.OldValue)
			{
				return;
			}

			var currentTaxCodeAttribute = TaxAttributes.Current;

			if (currentTaxCodeAttribute.SettingLevel == SettingLevel.Employee)
			{
				PREmployeeTaxAttribute employeeTaxAttribute = SelectFrom<PREmployeeTaxAttribute>
				.Where<PREmployeeTaxAttribute.settingName.IsEqual<P.AsString>
					.And<PREmployeeTaxAttribute.bAccountID.IsEqual<P.AsInt>>>.View.Select(this, e.Row.SettingName, e.Row.EntityID).FirstOrDefault();

				if (employeeTaxAttribute != null)
				{
					employeeTaxAttribute.Value = e.Row.Value;
					EmployeeTaxAttribute.Update(employeeTaxAttribute);
				}
			}

			if (currentTaxCodeAttribute.Value != row.Value)
			{
				TaxAttributes.Cache.RaiseExceptionHandling<PRTaxCodeAttribute.value>(
					currentTaxCodeAttribute,
					currentTaxCodeAttribute.Value,
					new PXSetPropertyException(currentTaxCodeAttribute, Messages.EntitiesHaveDifferentValues, PXErrorLevel.Warning));
			}
		}

		protected virtual void _(Events.FieldUpdated<PREntityCompanyTaxAttribute, PREntityCompanyTaxAttribute.value> e)
		{
			PREntityCompanyTaxAttribute row = e.Row;

			if (row == null || e.NewValue == e.OldValue)
			{
				return;
			}

			var currentCompanyAttribute = CompanyAttributes.Current;

			if (currentCompanyAttribute.SettingLevel == SettingLevel.Employee)
			{
				PREmployeeAttribute employeeAttribute = SelectFrom<PREmployeeAttribute>
				.Where<PREmployeeAttribute.settingName.IsEqual<P.AsString>
					.And<PREmployeeAttribute.bAccountID.IsEqual<P.AsInt>>>.View.Select(this, e.Row.SettingName, e.Row.EntityID).FirstOrDefault();

				if (employeeAttribute != null)
				{
					employeeAttribute.Value = e.Row.Value;
					EmployeeAttribute.Update(employeeAttribute);
				}
			}

			if (currentCompanyAttribute.Value != row.Value)
			{
				CompanyAttributes.Cache.RaiseExceptionHandling<PRCompanyTaxAttribute.value>(
					currentCompanyAttribute,
					currentCompanyAttribute.Value,
					new PXSetPropertyException(currentCompanyAttribute, Messages.EntitiesHaveDifferentValues, PXErrorLevel.Warning));
			}
		}

		protected virtual void _(Events.FieldUpdated<PRTaxRegistrationAttribute, PRTaxRegistrationAttribute.value> e)
		{
			if (e.Row == null || TaxAttributes.Current.IsTaxAgency == true)
			{
				return;
			} 

			var currentTaxAttribute = TaxAttributes.Current;

			if ((string)e.NewValue != currentTaxAttribute.Value)
			{
				TaxAttributes.Cache.RaiseExceptionHandling<PRTaxCodeAttribute.value>(
					currentTaxAttribute,
					currentTaxAttribute.Value,
					new PXSetPropertyException(currentTaxAttribute, Messages.EntitiesHaveDifferentValues, PXErrorLevel.Warning));
			}
		}

		protected virtual void _(Events.FieldVerifying<PRTaxRegistrationAttribute, PRTaxRegistrationAttribute.taxRegistrationID> e)
		{
			if (e.NewValue == null)
			{
				return;
			}

			string newValue = (string)e.NewValue;

			var taxRegistration = SelectFrom<PRTaxRegistration>
				.Where<PRTaxRegistration.taxRegistrationID.IsEqual<P.AsString>>
				.View.Select(this, newValue).TopFirst;

			if (taxRegistration == null)
			{
				throw new PXSetPropertyException(e.Row, Messages.TaxRegistrationDoesNotExist);
			}
		}

		public virtual void _(Events.RowPersisting<PRTaxCode> e)
		{
			PXCache cache = e.Cache;
			PRTaxCode taxCode = e.Row;
			if (taxCode != null)
			{
				if (Setup.Current.TaxExpenseAcctDefault == PRTaxAcctSubDefault.MaskTaxCode && taxCode.TaxCategory != TaxCategory.EmployeeWithholding)
				{
					if (taxCode.ExpenseAcctID == null)
					{
						cache.RaiseExceptionHandling<PRTaxCode.expenseAcctID>(taxCode, taxCode.ExpenseAcctID, new PXSetPropertyException(ErrorMessages.FieldIsEmpty, PXErrorLevel.Error));
					}
					if (taxCode.ExpenseSubID == null)
					{
						cache.RaiseExceptionHandling<PRTaxCode.expenseSubID>(taxCode, taxCode.ExpenseSubID, new PXSetPropertyException(ErrorMessages.FieldIsEmpty, PXErrorLevel.Error));
					}
				}
				if (Setup.Current.TaxLiabilityAcctDefault == PRTaxAcctSubDefault.MaskTaxCode)
				{
					if (taxCode.LiabilityAcctID == null)
					{
						cache.RaiseExceptionHandling<PRTaxCode.liabilityAcctID>(taxCode, taxCode.LiabilityAcctID, new PXSetPropertyException(ErrorMessages.FieldIsEmpty, PXErrorLevel.Error));
					}
					if (taxCode.LiabilitySubID == null)
					{
						cache.RaiseExceptionHandling<PRTaxCode.liabilitySubID>(taxCode, taxCode.LiabilitySubID, new PXSetPropertyException(ErrorMessages.FieldIsEmpty, PXErrorLevel.Error));
					}
				}
				if (taxCode.BAccountID != null && taxCode.TaxInvDescrType == null)
				{
					cache.RaiseExceptionHandling<PRTaxCode.taxInvDescrType>(taxCode, taxCode.TaxInvDescrType, new PXSetPropertyException(Messages.TaxInvDescrTypeCantBeEmpty, PXErrorLevel.RowError));
				}
			}
		}

		public virtual void _(Events.RowPersisting<PRTaxCodeAttribute> e)
		{
			if (e.Row.ErrorLevel == (int?)PXErrorLevel.RowError)
			{
				e.Cache.RaiseExceptionHandling<PRTaxCodeAttribute.value>(
					e.Row,
					e.Row.Value,
					new PXSetPropertyException(Messages.ValueBlankAndRequired, PXErrorLevel.RowError));
			}

			if (e.Row.Required == true)
			{
				var entityTaxCodeAttributesWithEmptyValues = SelectFrom<PREntityTaxCodeAttribute>
						.Where<PREntityTaxCodeAttribute.taxID.IsEqual<P.AsInt>
							.And<PREntityTaxCodeAttribute.settingName.IsEqual<P.AsString>>
							.And<PREntityTaxCodeAttribute.entityType.IsEqual<P.AsString>>
							.And<PREntityTaxCodeAttribute.value.IsNull>>.View.Select(this, e.Row.TaxID, e.Row.SettingName, e.Row.SettingLevel).ToList();

				if (entityTaxCodeAttributesWithEmptyValues.Any())
				{
					e.Cache.RaiseExceptionHandling<PRTaxCodeAttribute.value>(
						e.Row,
						e.Row.Value,
						new PXSetPropertyException(e.Row, Messages.EntitiesHaveEmptyValues, PXErrorLevel.RowError));
				}
			}
		}

		public virtual void _(Events.RowPersisting<PRCompanyTaxAttribute> e)
		{
			// Skip these checks if IsEmployeeSpecific is equal to true since it's hidden in the Global Tax Settings section
			if (e.Row.IsEmployeeSpecific != true)
			{
				if (e.Row.ErrorLevel == (int?)PXErrorLevel.RowError)
				{
					e.Cache.RaiseExceptionHandling<PRCompanyTaxAttribute.value>(
						e.Row,
						e.Row.Value,
						new PXSetPropertyException(Messages.ValueBlankAndRequiredAndNotOverridable, PXErrorLevel.RowError));
				}

				if (e.Row.Required == true)
				{
					var entityCompanyTaxAttributesWithEmptyValues = SelectFrom<PREntityCompanyTaxAttribute>
							.Where<PREntityCompanyTaxAttribute.settingName.IsEqual<P.AsString>
								.And<PREntityCompanyTaxAttribute.entityType.IsEqual<P.AsString>>
								.And<PREntityCompanyTaxAttribute.value.IsNull>>.View.Select(this, e.Row.SettingName, e.Row.SettingLevel).ToList();

					if (entityCompanyTaxAttributesWithEmptyValues.Any())
					{
						e.Cache.RaiseExceptionHandling<PRCompanyTaxAttribute.value>(
							e.Row,
							e.Row.Value,
							new PXSetPropertyException(e.Row, Messages.EntitiesHaveEmptyValues, PXErrorLevel.RowError));
					}
				}
			}
		}

		public virtual void _(Events.RowPersisted<PRTaxCode> e)
		{
			if ((e.Operation & PXDBOperation.Command) != PXDBOperation.Insert || e.TranStatus != PXTranStatus.Open
				|| e.Row.CountryID != LocationConstants.CanadaCountryCode)
			{
				return;
			}

			HashSet<string> earningTypesWithExistingRecord = EarningTypeDetails.Select(e.Row.TaxID, LocationConstants.CanadaCountryCode).FirstTableItems
				.Select(x => x.TypeCD).ToHashSet();

			foreach (EPEarningType earningType in SelectFrom<EPEarningType>.View.Select(this).FirstTableItems.Where(x => !earningTypesWithExistingRecord.Contains(x.TypeCD)))
			{
				PREarningTypeDetail detail = PREarningTypeMaint.CreateEarningTypeDetail<PREarningTypeDetail>(earningType, e.Row);
				if (detail != null)
				{
					detail = EarningTypeDetails.Insert(detail);
					// Acuminator disable once PX1043 SavingChangesInEventHandlers
					// [e.TranStatus == Open is checked in the first line of this method]
					EarningTypeDetails.Cache.PersistInserted(detail);
				}
			}

			HashSet<int?> deductCodesWithExistingRecord = DeductCodeDetails.Select(e.Row.TaxID, LocationConstants.CanadaCountryCode).FirstTableItems
				.Select(x => x.CodeID).ToHashSet();

			foreach (PRDeductCode deductCode in SelectFrom<PRDeductCode>
				.Where<PRDeductCode.countryID.IsEqual<BQLLocationConstants.CountryCAN>
					.And<PRDeductCode.benefitTypeCDCAN.IsNotNull>>
				.View.Select(this).FirstTableItems.Where(x => !deductCodesWithExistingRecord.Contains(x.CodeID)))
			{
				PRDeductCodeDetail detail = new PRDeductCodeDetail()
				{
					CodeID = deductCode.CodeID,
					TaxID = e.Row.TaxID
				};

				PRDedBenCodeMaint.SetDetailTaxability(deductCode.BenefitTypeCDCAN.Value, e.Row, LocationConstants.CanadaCountryCode, detail);
				detail = DeductCodeDetails.Insert(detail);
				// Acuminator disable once PX1043 SavingChangesInEventHandlers
				// [e.TranStatus == Open is checked in the first line of this method]
				DeductCodeDetails.Cache.PersistInserted(detail);
			}
		}

		protected virtual void _(Events.FieldDefaulting<PRTaxRegistrationAttribute, PRTaxRegistrationAttribute.taxID> e)
		{
			if (TaxAttributes.Current.TaxID != null)
			{
				e.NewValue = TaxAttributes.Current.TaxID;
			}
		}

		protected virtual void _(Events.FieldDefaulting<PRTaxRegistrationAttribute, PRTaxRegistrationAttribute.settingName> e)
		{
			if (TaxAttributes.Current.SettingName != null)
			{
				e.NewValue = TaxAttributes.Current.SettingName;
			}
		}

		protected virtual void _(Events.RowInserting<PRTaxRegistrationAttribute> e)
		{
			if (e.Row == null) return;

			ValidateTaxRegistrationIsUnique(e.Row);
		}

		#endregion Events

		#region Helpers
		protected virtual void CreateTaxesForAllUSLocations(out List<PRTaxCode> newTaxes, out List<PRTaxCode> updatedTaxes)
		{
			newTaxes = new List<PRTaxCode>();
			updatedTaxes = new List<PRTaxCode>();

			List<Address> addresses = Addresses.Select().FirstTableItems.ToList();
			var addressesToUpdate = addresses.Where(se => String.IsNullOrEmpty(se.TaxLocationCode) || String.IsNullOrEmpty(se.TaxLocationCodeFull)).ToList();

			if (addressesToUpdate.Count > 0)
			{
				addresses = addresses.Except(addressesToUpdate).ToList();
				addresses.AddRange(TaxLocationHelpers.GetUpdatedAddressLocationCodes(addressesToUpdate));
			}
			List<Address> usAddresses = addresses.Where(x => x.CountryID == LocationConstants.USCountryCode).ToList();

			string includeRailroadTaxesSettingName = GetIncludeRailroadTaxesSettingName();

			bool includeRailroadTaxes =
				SelectFrom<PRCompanyTaxAttribute>
					.Where<PRCompanyTaxAttribute.settingName.IsEqual<P.AsString>>.View
					.Select(this, includeRailroadTaxesSettingName).FirstTableItems
					.Any(x => bool.TryParse(x.Value, out bool boolValue) && boolValue)
				|| SelectFrom<PREmployeeAttribute>
					.InnerJoin<PREmployee>.On<PREmployee.bAccountID.IsEqual<PREmployeeAttribute.bAccountID>>
					.Where<PREmployeeAttribute.settingName.IsEqual<P.AsString>
						.And<PREmployee.activeInPayroll.IsEqual<True>>>.View
					.Select(this, includeRailroadTaxesSettingName).FirstTableItems
					.Any(x => bool.TryParse(x.Value, out bool boolValue) && boolValue);

			List<PRTaxCode> existingTaxes = AllTaxesIncludingSoftDeleted.Select().FirstTableItems.ToList();

			var payrollService = new PayrollTaxClient(Filter.Current.CountryID);
			List<WSTaxType> webServiceTaxes = payrollService.GetAllLocationTaxTypes(usAddresses, includeRailroadTaxes)
				.Distinct(new TaxTypeEqualityComparer())
				.ToList();

			foreach (WSTaxType taxType in webServiceTaxes)
			{
				PRTaxCode existingTax = existingTaxes.FirstOrDefault(y => y.TaxUniqueCode == taxType.UniqueTaxID);
				if (existingTax == null)
				{
					if (taxType.IsImplemented)
					{
						ParseSymmetryTax(taxType, out string stateAbbr, out string localTaxID, out string municipalCode);
						PRTaxCode newTaxCode = CreateTax(taxType, stateAbbr, localTaxID, municipalCode);
						if (newTaxCode != null)
						{
							newTaxes.Add(newTaxCode);
						}
					}
					else
					{
						PXTrace.WriteWarning(Messages.TaxTypeIsNotImplemented, taxType.TaxID);
					}
				}
				else
				{
					bool updated = false;
					if (existingTax.TypeName != taxType.TypeName)
					{
						existingTax.TypeName = taxType.TypeName;
						updated = true;
					}

					if (existingTax.JurisdictionLevel != TaxJurisdiction.GetTaxJurisdiction(taxType.TaxJurisdiction))
					{
						existingTax.JurisdictionLevel = TaxJurisdiction.GetTaxJurisdiction(taxType.TaxJurisdiction);
						updated = true;
					}

					if (existingTax.TaxCategory != TaxCategory.GetTaxCategory(taxType.TaxCategory))
					{
						existingTax.TaxCategory = TaxCategory.GetTaxCategory(taxType.TaxCategory);
						updated = true;
					}

					if (existingTax.IsDeleted == true)
					{
						existingTax.IsDeleted = false;
						updated = true;
					}

					if (updated)
					{
						updatedTaxes.Add(existingTax);
						Taxes.Update(existingTax);
					}
				}
			}

			if (updatedTaxes.Any())
			{
				Actions.PressSave();
			}

			SoftDeleteUnreturnedWebServiceTaxes(existingTaxes, webServiceTaxes);
		}

		protected virtual void SoftDeleteUnreturnedWebServiceTaxes(List<PRTaxCode> existingTaxes, List<WSTaxType> webServiceTaxes)
		{
			List<PRTaxCode> taxesRequiringSoftDelete = existingTaxes.Where(x => (x.IsDeleted == false) &&
				!webServiceTaxes.Any(y => y.UniqueTaxID == x.TaxUniqueCode)).ToList();

			foreach (PRTaxCode taxCode in taxesRequiringSoftDelete)
			{
				taxCode.IsDeleted = true;
				Taxes.Update(taxCode);
			}

			if (taxesRequiringSoftDelete.Any())
			{
				Actions.PressSave();
			}
		}

		protected virtual void ParseSymmetryTax(WSTaxType taxType, out string stateAbbr, out string localTaxID, out string municipalCode)
		{
			localTaxID = string.Empty;
			municipalCode = string.Empty;

			string taxJurisdiction = TaxJurisdiction.GetTaxJurisdiction(taxType.TaxJurisdiction);
			if (taxJurisdiction == TaxJurisdiction.Federal)
			{
				stateAbbr = PRSubnationalEntity.GetFederal(Filter.Current.CountryID).Abbr;
			}
			else
			{
				stateAbbr = PRSubnationalEntity.FromLocationCode(Filter.Current.CountryID, int.Parse(taxType.LocationCode.Split('-')[0])).Abbr;
				if (taxJurisdiction == TaxJurisdiction.Local)
				{
					localTaxID = taxType.LocationCode.Split('-')[1];
					if (localTaxID == "000")
					{
						localTaxID = taxType.SchoolDistrictCode;
					}
				}
				else if (taxJurisdiction == TaxJurisdiction.Municipal)
				{
					municipalCode = taxType.LocationCode.Split('-')[2];
				}
			}
		}

		protected virtual PRTaxCode CreateTax(WSTaxType taxType, string stateAbbr, string localTaxID, string municipalCode)
		{
			string taxCD = taxType.TaxID.Replace('_', ' ');
			string taxJurisdiction = TaxJurisdiction.GetTaxJurisdiction(taxType.TaxJurisdiction);
			if (taxJurisdiction != TaxJurisdiction.Federal)
			{
				taxCD = string.Join(" ", stateAbbr, taxCD);
				if (taxJurisdiction == TaxJurisdiction.Local)
				{
					taxCD = string.Join(" ", taxCD, localTaxID);
				}
				else if (taxJurisdiction == TaxJurisdiction.Municipal)
				{
					taxCD = string.Join(" ", taxCD, municipalCode);
				}
				else if (taxJurisdiction == TaxJurisdiction.SchoolDistrict)
				{
					taxCD = string.Join(" ", taxCD, taxType.SchoolDistrictCode);
				}
			}

			PRTaxCode newTaxCode = new PRTaxCode();
			int taxCDFieldLength = Taxes.Cache.GetAttributesOfType<PXDBStringAttribute>(newTaxCode, nameof(PRTaxCode.taxCD)).First().Length;
			newTaxCode.TaxCD = taxCD.Length > taxCDFieldLength ? taxCD.Substring(0, taxCDFieldLength) : taxCD;

			newTaxCode.JurisdictionLevel = taxJurisdiction;
			newTaxCode.TaxCategory = TaxCategory.GetTaxCategory(taxType.TaxCategory);
			newTaxCode.TypeName = taxType.TypeName;
			newTaxCode.TaxUniqueCode = taxType.UniqueTaxID;

			int typeDescriptionLength = Taxes.Cache.GetAttributesOfType<PXDBStringAttribute>(newTaxCode, nameof(PRTaxCode.TaxTypeDescription)).First().Length;
			newTaxCode.TaxTypeDescription = taxType.TaxIDDescription.Length > typeDescriptionLength ? taxType.TaxIDDescription.Substring(0, typeDescriptionLength) : taxType.TaxIDDescription;

			if (taxJurisdiction != TaxJurisdiction.Federal)
			{
				newTaxCode.TaxState = stateAbbr;
			}

			int descriptionLength = Taxes.Cache.GetAttributesOfType<PXDBStringAttribute>(newTaxCode, nameof(PRTaxCode.description)).First().Length;
			newTaxCode.Description = taxType.Description.Length > descriptionLength ? taxType.Description.Substring(0, descriptionLength) : taxType.Description;
			return newTaxCode;
		}

		protected virtual void CreateTaxes(List<WSTaxType> applicableTaxes, out List<PRTaxCode> newTaxes, out List<PRTaxCode> updatedTaxes)
		{
			newTaxes = new List<PRTaxCode>();
			updatedTaxes = new List<PRTaxCode>();
			Dictionary<string, PRTaxCode> existingTaxes = AllTaxes.Select().FirstTableItems.ToDictionary(k => k.TaxUniqueCode, v => v);
			foreach (WSTaxType webServiceTax in applicableTaxes)
			{
				if (!existingTaxes.TryGetValue(webServiceTax.UniqueTaxID, out PRTaxCode existingTax))
				{
					ParseVertexTax(webServiceTax, out string stateAbbr, out string localTaxID, out string municipalCode);
					PRTaxCode newTaxCode = CreateTax(webServiceTax, stateAbbr, localTaxID, municipalCode);
					if (newTaxCode != null)
					{
						newTaxes.Add(newTaxCode);
					}
				}
				else if (existingTax.TaxCategory != TaxCategory.GetTaxCategory(webServiceTax.TaxCategory)
					|| existingTax.JurisdictionLevel != TaxJurisdiction.GetTaxJurisdiction(webServiceTax.TaxJurisdiction)
					|| existingTax.TaxTypeDescription != webServiceTax.TaxIDDescription)
				{
					existingTax.TaxCategory = TaxCategory.GetTaxCategory(webServiceTax.TaxCategory);
					existingTax.JurisdictionLevel = TaxJurisdiction.GetTaxJurisdiction(webServiceTax.TaxJurisdiction);
					existingTax.TaxTypeDescription = webServiceTax.TaxIDDescription;
					updatedTaxes.Add(existingTax);
				}
			}
		}

		protected virtual void ParseVertexTax(WSTaxType taxType, out string stateAbbr, out string localTaxID, out string municipalCode)
		{
			localTaxID = string.Empty;
			municipalCode = string.Empty;

			GeoCode geo = new GeoCodeParser(taxType.LocationCode);
			string taxJurisdiction = TaxJurisdiction.GetTaxJurisdiction(taxType.TaxJurisdiction);
			if (taxJurisdiction == TaxJurisdiction.Federal)
			{
				stateAbbr = PRSubnationalEntity.GetFederal(Filter.Current.CountryID).Abbr;
			}
			else
			{
				uint stateCode = Filter.Current.CountryID == LocationConstants.USCountryCode ? geo.StateCode : geo.CountyCode;
				stateAbbr = PRSubnationalEntity.FromLocationCode(Filter.Current.CountryID, (int)stateCode).Abbr;
			}

			if (taxJurisdiction == TaxJurisdiction.Local)
			{
				localTaxID = geo.CountyCode.ToString();
			}
			else if (taxJurisdiction == TaxJurisdiction.Municipal)
			{
				municipalCode = geo.CityCode.ToString();
			}
		}

		protected virtual void ValidateTaxAttributes(List<PRTaxCode> taxes)
		{
			foreach (PRTaxCode taxCodeWithError in GetTaxAttributeErrors(taxes).Where(x => x.ErrorLevel != null && x.ErrorLevel != (int?)PXErrorLevel.Undefined))
			{
				SetTaxCodeError(Taxes.Cache, taxCodeWithError);
			}
		}

		protected virtual void SetTaxCodeError(PXCache cache, PRTaxCode taxCode)
		{
			(string previousErrorMsg, PXErrorLevel previousErrorLevel) = PXUIFieldAttribute.GetErrorWithLevel<PRTaxCode.taxCD>(cache, taxCode);
			bool previousErrorIsRelated = previousErrorMsg == Messages.ValueBlankAndRequired || previousErrorMsg == Messages.NewTaxSetting;

			if (taxCode.ErrorLevel == (int?)PXErrorLevel.RowError)
			{
				PXUIFieldAttribute.SetError(cache, taxCode, nameof(taxCode.TaxCD), Messages.ValueBlankAndRequired, taxCode.TaxCD, false, PXErrorLevel.RowError);
			}
			else if ((taxCode.ErrorLevel == (int?)PXErrorLevel.RowWarning || cache.GetStatus(taxCode) == PXEntryStatus.Inserted) &&
				(previousErrorLevel != PXErrorLevel.RowError || previousErrorIsRelated))
			{
				PXUIFieldAttribute.SetError(cache, taxCode, nameof(taxCode.TaxCD), Messages.NewTaxSetting, taxCode.TaxCD, false, PXErrorLevel.RowWarning);
			}
			else if (taxCode.ErrorLevel == (int?)PXErrorLevel.Undefined && previousErrorIsRelated)
			{
				PXUIFieldAttribute.SetError(cache, taxCode, nameof(taxCode.TaxCD), "", taxCode.TaxCD, false, PXErrorLevel.Undefined);
			}
		}

		protected virtual IEnumerable<PRTaxCode> GetTaxAttributeErrors(List<PRTaxCode> taxes)
		{
			PRTaxCode restoreCurrent = Taxes.Current;
			try
			{
				foreach (PRTaxCode taxCode in taxes)
				{
					Taxes.Current = taxCode;
					foreach (PRTaxCodeAttribute taxAttribute in TaxAttributes.Select().FirstTableItems)
					{
						// Raising FieldSelecting on PRTaxCodeAttribute will set error on the attribute and propagate
						// the error/warning to the tax code
						object value = taxAttribute.Value;
						TaxAttributes.Cache.RaiseFieldSelecting<PRTaxCodeAttribute.value>(taxAttribute, ref value, false);
					}

					yield return taxCode;
				}
			}
			finally
			{
				Taxes.Current = restoreCurrent;
			}
		}

		protected static void AssignEmployeeTaxes(List<PREmployee> list)
		{
			PREmployeePayrollSettingsMaint employeeGraph = PXGraph.CreateInstance<PREmployeePayrollSettingsMaint>();
			employeeGraph.IsMassImportTaxesInProgress = true;
			foreach (PREmployee employee in list)
			{
				try
				{
					PXProcessing.SetCurrentItem(employee);
					employeeGraph.Clear();
					employeeGraph.CurrentPayrollEmployee.Current = employee;
					employeeGraph.ImportTaxesProc(true);
					employeeGraph.Persist();
					PXProcessing.SetProcessed();
				}
				catch
				{
					PXProcessing.SetError(list.IndexOf(employee), Messages.CantAssignTaxesToEmployee);
				}
			}
		}

		protected virtual void AdjustTaxCDForDuplicate(PRTaxCode row)
		{
			int similarTaxCodes = SelectFrom<PRTaxCode>
				.Where<PRTaxCode.isDeleted.IsEqual<False>>.View
				.Select(this).FirstTableItems.Count(x => x.TaxCD.StartsWith(row.TaxCD));

			if (similarTaxCodes > 0)
			{
				int taxCDFieldLength = Taxes.Cache.GetAttributesOfType<PXDBStringAttribute>(row, nameof(PRTaxCode.taxCD)).First().Length;
				row.TaxCD = row.TaxCD.Length >= taxCDFieldLength ? row.TaxCD.Substring(0, taxCDFieldLength - 1) : row.TaxCD;
				row.TaxCD = $"{row.TaxCD}{(char)('a' + similarTaxCodes)}";
			}
		}

		public static string GetIncludeRailroadTaxesSettingName()
		{
			var metaAttr = new EmployeeLocationSettingsAttribute(LocationConstants.USFederalStateCode, string.Empty);
			return MetaDynamicSetting<EmployeeLocationSettingsAttribute>.GetUniqueSettingName(metaAttr, WebserviceContants.IncludeRailroadTaxesSetting);
		}

		public virtual void UpdateEarningTypeTaxability()
		{
			PREarningTypeMaint earningTypeGraph = CreateInstance<PREarningTypeMaint>();
			foreach (EPEarningType earningType in SelectFrom<EPEarningType>.View.Select(this))
			{
				PREarningType prEarningType = PXCache<EPEarningType>.GetExtension<PREarningType>(earningType);
				if (prEarningType == null)
				{
					continue;
				}

				earningTypeGraph.EarningTypes.Current = earningType;
				earningTypeGraph.UpdateTaxabilitySettings(prEarningType);
				earningTypeGraph.InsertMissingTaxDetails(earningType, false);
			}

			earningTypeGraph.Actions.PressSave();
		}

		public virtual void UpdateDeductionCodeTaxability()
		{
			PRDedBenCodeMaint deductCodeGraph = CreateInstance<PRDedBenCodeMaint>();
			foreach (PRDeductCode deductCode in SelectFrom<PRDeductCode>.View.Select(this))
			{
				deductCodeGraph.Document.Current = deductCode;
				deductCodeGraph.UpdateCANTaxabilitySettings(deductCode);
				deductCodeGraph.InsertMissingCANTaxDetails(deductCode, false);
			}

			deductCodeGraph.Actions.PressSave();
		}

		protected virtual void PopulateTaxCodeEntities(string settingLevel)
		{
			var currentTaxAttribute = TaxAttributes.Current;

			if (settingLevel == SettingLevel.Company)
			{
				foreach (Organization org in SelectFrom<Organization>.View.Select(this))
				{
					HandleEntityTaxCodeAttributeChange(currentTaxAttribute, org.BAccountID, currentTaxAttribute.Value);
				}
			}
			else if (settingLevel == SettingLevel.Branch)
			{
				foreach (Branch branch in SelectFrom<Branch>.View.Select(this))
				{
					HandleEntityTaxCodeAttributeChange(currentTaxAttribute, branch.BAccountID, currentTaxAttribute.Value);
				}
			}
			else if (settingLevel == SettingLevel.Employee)
			{
				foreach (PREmployee employee in SelectFrom<PREmployee>.View.Select(this))
				{
					HandleEntityTaxCodeAttributeChange(currentTaxAttribute, employee.BAccountID, currentTaxAttribute.Value);
				}
			}
			else if (settingLevel == SettingLevel.Fein)
			{
				foreach(PRTaxRegistrationAttribute taxRegistrationAttribute in TaxRegistrationAttribute.Select())
				{
					TaxRegistrationAttribute.Cache.SetValue<PREntityTaxCodeAttribute.value>(taxRegistrationAttribute, currentTaxAttribute.Value);
					TaxRegistrationAttribute.Update(taxRegistrationAttribute);
				}
			}
		}

		protected virtual void PopulateCompanyTaxEntities(string settingLevel)
		{
			var currentCompanyAttribute = CompanyAttributes.Current;

			if (settingLevel == SettingLevel.Company)
			{
				foreach (Organization org in SelectFrom<Organization>.View.Select(this))
				{
					HandleEntityCompanyTaxAttributeChange(currentCompanyAttribute, org.BAccountID, currentCompanyAttribute.Value);
				}
			}
			else if (settingLevel == SettingLevel.Branch)
			{
				foreach (Branch branch in SelectFrom<Branch>.View.Select(this))
				{
					HandleEntityCompanyTaxAttributeChange(currentCompanyAttribute, branch.BAccountID, currentCompanyAttribute.Value);
				}
			}
			else if (settingLevel == SettingLevel.Employee)
			{
				foreach (PREmployee employee in SelectFrom<PREmployee>.View.Select(this))
				{
					HandleEntityCompanyTaxAttributeChange(currentCompanyAttribute, employee.BAccountID, currentCompanyAttribute.Value);
				}
			}
		}

		protected virtual void HandleEntityTaxCodeAttributeChange(PRTaxCodeAttribute currentTaxAttribute, int? entityID, string value)
		{
			PREntityTaxCodeAttribute entityTaxCodeAttribute = GetEntityTaxCodeAttribute(currentTaxAttribute.TaxID, entityID, currentTaxAttribute.SettingName);

			if (entityTaxCodeAttribute == null)
			{
				entityTaxCodeAttribute = new PREntityTaxCodeAttribute
				{
					TaxID = currentTaxAttribute.TaxID,
					SettingName = currentTaxAttribute.SettingName,
					EntityID = entityID,
					EntityType = currentTaxAttribute.SettingLevel,
					Value = value
				};

				EntityTaxCodeAttribute.Insert(entityTaxCodeAttribute);
			}
			else if (entityTaxCodeAttribute.Value != value)
			{
				EntityTaxCodeAttribute.Cache.SetValue<PREntityTaxCodeAttribute.value>(entityTaxCodeAttribute, value);
				EntityTaxCodeAttribute.Update(entityTaxCodeAttribute);
			}
		}

		protected virtual PREntityTaxCodeAttribute GetEntityTaxCodeAttribute(int? taxID, int? entityID, string settingName)
		{
			return SelectFrom<PREntityTaxCodeAttribute>
					.Where<PREntityTaxCodeAttribute.taxID.IsEqual<@P.AsInt>
						.And<PREntityTaxCodeAttribute.entityID.IsEqual<@P.AsInt>>
						.And<PREntityTaxCodeAttribute.settingName.IsEqual<@P.AsString>>>
					.View.Select(this, taxID, entityID, settingName);
		}

		protected virtual void HandleEntityCompanyTaxAttributeChange(PRCompanyTaxAttribute currentCompanyAttribute, int? entityID, string value)
		{
			PREntityCompanyTaxAttribute entityCompanyTaxAttribute = GetEntityCompanyTaxAttribute(entityID, currentCompanyAttribute.SettingName);

			if (entityCompanyTaxAttribute == null)
			{
				entityCompanyTaxAttribute = new PREntityCompanyTaxAttribute
				{
					SettingName = currentCompanyAttribute.SettingName,
					EntityID = entityID,
					EntityType = currentCompanyAttribute.SettingLevel,
					Value = value
				};

				EntityCompanyTaxAttribute.Insert(entityCompanyTaxAttribute);
			}
			else if (entityCompanyTaxAttribute.Value != value)
			{
				EntityCompanyTaxAttribute.Cache.SetValue<PREntityCompanyTaxAttribute.value>(entityCompanyTaxAttribute, value);
				EntityCompanyTaxAttribute.Update(entityCompanyTaxAttribute);
			}
		}

		protected virtual PREntityCompanyTaxAttribute GetEntityCompanyTaxAttribute(int? entityID, string settingName)
		{
			return SelectFrom<PREntityCompanyTaxAttribute>
					.Where<PREntityCompanyTaxAttribute.entityID.IsEqual<@P.AsInt>
						.And<PREntityCompanyTaxAttribute.settingName.IsEqual<@P.AsString>>>
					.View.Select(this, entityID, settingName);
		}

		protected virtual void SetFieldStateForTaxCodeAttributeProjection(PXCache cache, PXFieldSelectingEventArgs args, PRTaxCodeAttribute currentTaxCodeAttribute)
		{
			ISettingDefinition settingDefinition = TaxAttributes.GetSettingDefinition(currentTaxCodeAttribute.SettingName);
			ISettingFieldDefinition settingFieldDefinition = TaxAttributes.GetSettingFieldDefinition(currentTaxCodeAttribute.SettingName);

			SetFieldStateBasedOnControlType(cache, args, settingDefinition, settingFieldDefinition, currentTaxCodeAttribute.Required);
		}

		protected virtual void SetFieldStateForCompanyTaxAttributeProjection(PXCache cache, PXFieldSelectingEventArgs args, PRCompanyTaxAttribute currentCompanyAttribute)
		{
			ISettingDefinition settingDefinition = CompanyAttributes.GetSettingDefinition(currentCompanyAttribute.SettingName);
			ISettingFieldDefinition settingFieldDefinition = CompanyAttributes.GetSettingFieldDefinition(currentCompanyAttribute.SettingName);

			SetFieldStateBasedOnControlType(cache, args, settingDefinition, settingFieldDefinition, currentCompanyAttribute.Required);
		}

		protected virtual void SetFieldStateBasedOnControlType(PXCache sender, PXFieldSelectingEventArgs e, ISettingDefinition settingDefinition, ISettingFieldDefinition settingFieldDefinition, bool? isRequired)
		{
			if (settingDefinition != null)
			{
				bool required = isRequired == true && settingFieldDefinition.ControlType != SettingControlType.CheckBox;

				if (settingFieldDefinition.ControlType == SettingControlType.Combo)
				{
					List<string> allowedValues = new List<string>();
					List<string> allowedLabels = new List<string>();

					foreach (var option in settingFieldDefinition.ComboListItems)
					{
						allowedValues.Add(option.Value);
						allowedLabels.Add(option.DisplayName);
					}

					e.ReturnState = PXStringState.CreateInstance(e.ReturnValue, 10,
						true, "Value", false, required ? 1 : -1, settingFieldDefinition.EntryMask, allowedValues.ToArray(), allowedLabels.ToArray(),
						true, null);
				}
				else if (settingFieldDefinition.ControlType == SettingControlType.CheckBox)
				{
					e.ReturnValue = e.ReturnValue ?? false;
					e.ReturnState = PXFieldState.CreateInstance(e.ReturnValue, typeof(bool), false, false, required ? 1 : -1,
						null, null, false, "Value", null, null, null, PXErrorLevel.Undefined, true, true,
						null, PXUIVisibility.Visible, null, null, null);
				}
				else if (settingFieldDefinition.ControlType == SettingControlType.Datetime)
				{
					e.ReturnState = PXDateState.CreateInstance(e.ReturnValue, "Value", false, required ? 1 : -1,
						settingFieldDefinition.EntryMask, settingFieldDefinition.EntryMask, null, null);
				}
				else if (settingFieldDefinition.ControlType == SettingControlType.Decimal)
				{
					decimal currentValue;
					if (decimal.TryParse(e.ReturnState as string, out currentValue))
						e.ReturnState = (decimal?)currentValue;

					e.ReturnState = PXFieldState.CreateInstance(e.ReturnValue, typeof(decimal), false, false, required ? 1 : -1,
						settingFieldDefinition.Precision, null, false, "Value", null, null, null, PXErrorLevel.Undefined, true, true,
						null, PXUIVisibility.Visible, null, null, null);
				}
				else
				{
					//Display SettingControlType.Text
					e.ReturnState = PXStringState.CreateInstance(e.ReturnValue, 60, null,
						"Value", false, required ? 1 : -1, settingFieldDefinition.EntryMask, null, null, true, null);
				}
			}
		}

		protected virtual Tuple<string, string>[] GetSettingLevelValuesAndLabels(FEINDisplayMode displayMode)
		{
			if (displayMode == FEINDisplayMode.FEINOnly)
			{
				return new List<Tuple<string, string>>()
				{
					new Tuple<string, string>(SettingLevel.Fein, Messages.FEIN_Value)
				}.ToArray();
			}

			List<Tuple<string, string>> valuesAndLabels = new List<Tuple<string, string>>()
			{
				new Tuple<string, string>(SettingLevel.Global, Messages.Global_Value),
				new Tuple<string, string>(SettingLevel.Employee, Messages.Employee_Value),
			};

			if (PXAccess.FeatureInstalled<FeaturesSet.branch>() && CurrentUserInformationProvider.GetActiveBranches().Any())
			{
				valuesAndLabels.Insert(1, new Tuple<string, string>(SettingLevel.Branch, Messages.Branch_Value));
			}

			if (PXAccess.FeatureInstalled<FeaturesSet.multiCompany>() && CurrentUserInformationProvider.GetOrganizations().Any())
			{
				valuesAndLabels.Insert(1, new Tuple<string, string>(SettingLevel.Company, Messages.Company_Value));
			}

			if (displayMode == FEINDisplayMode.FEINWithOtherSettings)
			{
				valuesAndLabels.Insert(valuesAndLabels.Count, new Tuple<string, string>(SettingLevel.Fein, Messages.FEIN_Value));
			}

			return valuesAndLabels.ToArray();
		}

		protected virtual bool CurrentUserHasRoleAccess(string roleName)
		{
			if (roleName != null)
			{
				return SelectFrom<PX.SM.UsersInRoles>
				.Where<PX.SM.UsersInRoles.username.IsEqual<AccessInfo.userName.FromCurrent>
					.And<PX.SM.UsersInRoles.rolename.IsEqual<P.AsString>>>.View.Select(this, roleName).Any();
			}

			return false;
		}

		protected virtual void ValidateTaxRegistrationIsUnique(PRTaxRegistrationAttribute taxRegistrationAttribute)
		{
			var taxRegistrationAlreadyExist = SelectFrom<PRTaxRegistrationAttribute>
				.Where<PRTaxRegistrationAttribute.taxRegistrationID.IsEqual<P.AsString>
					.And<PRTaxRegistrationAttribute.taxID.IsEqual<P.AsInt>>
					.And<PRTaxRegistrationAttribute.settingName.IsEqual<P.AsString>>>
				.View.Select(this, taxRegistrationAttribute.TaxRegistrationID, taxRegistrationAttribute.TaxID, taxRegistrationAttribute.SettingName).Any();

			if (taxRegistrationAlreadyExist)
			{
				throw new PXSetPropertyException(taxRegistrationAttribute, Messages.TaxRegistrationDuplicate);
			}
		}

		protected virtual void RemoveDeprecatedRecords()
		{
			RemoveDeprecatedEntityTaxCodeAttributeAndTaxRegistrationRecords();
			RemoveDeprecatedEntityCompanyTaxAttributeRecords();
		}

		protected virtual void RemoveDeprecatedEntityTaxCodeAttributeAndTaxRegistrationRecords()
		{
			var deprecatedEntityTaxCodeAttributes = SelectFrom<PREntityTaxCodeAttribute>
				.InnerJoin<PRTaxCode>
					.On<PREntityTaxCodeAttribute.FK.TaxCode>
				.LeftJoin<PRTaxCodeAttribute>
					.On<PREntityTaxCodeAttribute.FK.TaxCodeAttribute>
				.Where<PRTaxCode.isDeleted.IsEqual<False>
					.And<PRTaxCodeAttribute.taxID.IsNull>
					.And<PRTaxCodeAttribute.settingName.IsNull>>
				.View.Select(this).FirstTableItems.ToList();

			foreach (PREntityTaxCodeAttribute entityTaxCodeAttribute in deprecatedEntityTaxCodeAttributes)
			{
				EntityTaxCodeAttribute.Delete(entityTaxCodeAttribute);
			}

			if (deprecatedEntityTaxCodeAttributes.Any())
			{
				this.Actions.PressSave();
			}
		}

		protected virtual void RemoveDeprecatedEntityCompanyTaxAttributeRecords()
		{
			var deprecatedEntityCompanyTaxAttributes = SelectFrom<PREntityCompanyTaxAttribute>
				.LeftJoin<PRCompanyTaxAttribute>
					.On<PREntityCompanyTaxAttribute.settingName.IsEqual<PRCompanyTaxAttribute.settingName>>
				.Where<PRCompanyTaxAttribute.settingName.IsNull>
				.View
				.Select(this)
				.FirstTableItems
				.ToList();

			foreach (var entityCompanyTaxCodeAttribute in deprecatedEntityCompanyTaxAttributes)
			{
				EntityCompanyTaxAttribute.Delete(entityCompanyTaxCodeAttribute);
			}

			if (deprecatedEntityCompanyTaxAttributes.Any())
			{
				this.Actions.PressSave();
			}
		}

		#endregion Helpers
		#region Helper classes
		private class TaxTypeEqualityComparer : IEqualityComparer<WSTaxType>
		{
			public bool Equals(WSTaxType x, WSTaxType y)
			{
				return x.UniqueTaxID == y.UniqueTaxID;
			}

			public int GetHashCode(WSTaxType obj)
			{
				return obj.UniqueTaxID.GetHashCode();
			}
		}

		private class UpdateTaxesCustomInfo
		{
			public List<PRTaxCode> NewTaxes;
			public List<PRTaxCode> UpdatedTaxes;
			public bool ValidateTaxesNeeded = true;

			public UpdateTaxesCustomInfo(List<PRTaxCode> newTaxes, List<PRTaxCode> updatedTaxes)
			{
				NewTaxes = newTaxes;
				UpdatedTaxes = updatedTaxes;
			}
		}

		public class InvokablePXProcessing<TTable, TWhere> : PXProcessing<TTable, TWhere>
			where TTable : class, IBqlTable, new()
			where TWhere : IBqlWhere, new()
		{
			public InvokablePXProcessing(PXGraph graph) : base(graph) { }

			public IEnumerable Invoke(PXAdapter adapter)
			{
				return ProcessAll(adapter);
			}
		}

		[PXHidden]
		protected class BackgroundTaxDataUpdate : PXGraph<BackgroundTaxDataUpdate>
		{
			public SelectFrom<PRTaxUpdateHistory>.View TaxUpdateHistory;
			public SelectFrom<PRTaxSettingAdditionalInformation>.View TaxSettingAdditionalInformation;
			public SelectFrom<PRTaxWebServiceData>
				.Where<PRTaxWebServiceData.countryID.IsEqual<P.AsString>>.View TaxWebServiceData;

			public void UpdateUSBackgroundData()
			{
				PayrollUpdateClient updateClient = new PayrollUpdateClient();
				PRTaxUpdateHistory updateHistory = TaxUpdateHistory.SelectSingle() ?? new PRTaxUpdateHistory();
				DateTime utcNow = DateTime.UtcNow;
				updateHistory.LastCheckTime = utcNow;
				updateHistory.ServerTaxDefinitionTimestamp = updateClient.GetTaxDefinitionTimestamp();
				updateHistory.LastUpdateTime = utcNow;
				TaxUpdateHistory.Update(updateHistory);

				Dictionary<TaxSettingAdditionalInformationKey, TaxSettingDescription> additionalDescriptions;
				using (CsvReader reader = new CsvReader(new StreamReader(new MemoryStream(updateClient.GetTaxSettingsAdditionalDescription()), Encoding.UTF8), CultureInfo.InvariantCulture))
				{
					additionalDescriptions = reader.GetRecords<TaxSettingDescription>().ToDictionary(k => new TaxSettingAdditionalInformationKey(k), v => v);
				}
				UpdateCompanyTaxAttributeDescriptions(additionalDescriptions);
			}

			public void UpdateCanadaBackgroundData(List<WSTaxType> applicableTaxes)
			{
				// Merge list of applicable taxes from addresses with list of existing taxes to get
				// tax settings for old and new taxes
				IEnumerable<string> existingTaxIDs = SelectFrom<PRTaxCode>
					.Where<PRTaxCode.countryID.IsEqual<BQLLocationConstants.CountryCAN>
						.And<PRTaxCode.isDeleted.IsEqual<False>>>.View.Select(this).FirstTableItems.Select(x => x.TaxUniqueCode);

				List<string> applicableTaxIDs = applicableTaxes.Select(x => x.UniqueTaxID).Union(existingTaxIDs).ToList();

				PRWebServiceRestClient restClient = new PRWebServiceRestClient();
				List<PRCanadaProvince> provinces = restClient.GetSubnationalEntities<PRCanadaProvince>(LocationConstants.CanadaCountryCode).ToList();
				List<TaxSetting> taxSettings = restClient.GetTaxSettings(LocationConstants.CanadaCountryCode, applicableTaxIDs).ToList();
				List<DeductionType> deductionTypes = restClient.GetDeductionTypes(LocationConstants.CanadaCountryCode, applicableTaxIDs).ToList();
				List<WageType> wageTypes = restClient.GetWageTypes(applicableTaxIDs).ToList();
				List<ReportingType> reportingTypes = restClient.GetReportingTypes(LocationConstants.CanadaCountryCode).ToList();
				List<ReportingType> quebecReportingTypes = restClient.GetQuebecReportingTypes().ToList();

				PRTaxWebServiceData webServiceDataInDB = TaxWebServiceData.SelectSingle(LocationConstants.CanadaCountryCode)
					?? new PRTaxWebServiceData() { CountryID = LocationConstants.CanadaCountryCode };
				webServiceDataInDB.States = JsonConvert.SerializeObject(provinces);
				webServiceDataInDB.TaxSettings = JsonConvert.SerializeObject(taxSettings);
				webServiceDataInDB.DeductionTypes = JsonConvert.SerializeObject(deductionTypes);
				webServiceDataInDB.WageTypes = JsonConvert.SerializeObject(wageTypes);
				webServiceDataInDB.ReportingTypes = JsonConvert.SerializeObject(reportingTypes);
				webServiceDataInDB.QuebecReportingTypes = JsonConvert.SerializeObject(quebecReportingTypes);

				Dictionary<TaxSettingAdditionalInformationKey, TaxSettingDescription> additionalDescriptions = taxSettings
					.Select(
						x => new TaxSettingDescription()
						{
							AdditionalInformation = x.AdditionalInformation,
							FormBox = x.FormBox,
							UsedForSymmetry = x.UsedForTaxCalculation ?? true,
							TypeName = x.TypeName,
							SettingName = x.SettingName,
							State = x.State,
							CountryID = LocationConstants.CanadaCountryCode
						})
					.ToDictionary(k => new TaxSettingAdditionalInformationKey(k), v => v);
				UpdateCompanyTaxAttributeDescriptions(additionalDescriptions);

				TaxWebServiceData.Update(webServiceDataInDB);

				PRTaxUpdateHistory updateHistory = TaxUpdateHistory.SelectSingle() ?? new PRTaxUpdateHistory();
				DateTime utcNow = DateTime.UtcNow;
				updateHistory.LastCheckTime = utcNow;
				updateHistory.ServerTaxDefinitionTimestamp = restClient.GetTaxDefinitionTimestamp(LocationConstants.CanadaCountryCode);
				updateHistory.LastUpdateTime = utcNow;
				TaxUpdateHistory.Update(updateHistory);
			}

			protected virtual void UpdateCompanyTaxAttributeDescriptions(Dictionary<TaxSettingAdditionalInformationKey, TaxSettingDescription> additionalDescriptions)
			{
				List<PRTaxSettingAdditionalInformation> settingAdditionalInformation = TaxSettingAdditionalInformation.Select().FirstTableItems.ToList();
				foreach (PRTaxSettingAdditionalInformation setting in settingAdditionalInformation)
				{
					if (additionalDescriptions.TryGetValue(new TaxSettingAdditionalInformationKey(setting), out TaxSettingDescription definition))
					{
						setting.AdditionalInformation = definition.AdditionalInformation;
						setting.UsedForTaxCalculation = definition.UsedForSymmetry;
						setting.FormBox = definition.FormBox;
						TaxSettingAdditionalInformation.Update(setting);
					}
				}

				HashSet<TaxSettingAdditionalInformationKey> settingsDefinedInDB = settingAdditionalInformation.Select(x => new TaxSettingAdditionalInformationKey(x)).ToHashSet();
				foreach (TaxSettingDescription newDefinition in additionalDescriptions.Values.Where(x => !settingsDefinedInDB.Contains(new TaxSettingAdditionalInformationKey(x))))
				{
					TaxSettingAdditionalInformation.Insert(new PRTaxSettingAdditionalInformation()
					{
						TypeName = newDefinition.TypeName,
						SettingName = newDefinition.SettingName,
						AdditionalInformation = newDefinition.AdditionalInformation,
						UsedForTaxCalculation = newDefinition.UsedForSymmetry,
						FormBox = newDefinition.FormBox,
						State = string.IsNullOrEmpty(newDefinition.State) ? null : newDefinition.State,
						CountryID = newDefinition.CountryID
					});
				}

				TaxSettingAdditionalInformation.Cache.Persist(PXDBOperation.Insert);
				TaxSettingAdditionalInformation.Cache.Persist(PXDBOperation.Update);
			}

			public void _(Events.RowPersisting<PRTaxWebServiceData> e)
			{
				PRSubnationalEntity.ClearCachedEntities();
			}
		}
		#endregion
	}

	[PXHidden]
	[Serializable]
	public class PRTaxMaintenanceFilter : PXBqlTable, IBqlTable
	{
		#region CountryID
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		[PXString(2, IsFixed = true)]
		[PRCountry]
		[PXUIField(Visible = false)]
		public virtual string CountryID { get; set; }
		#endregion
		#region FilterStates
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Show Attributes Only for States That Have Tax Codes Set Up")]
		public bool? FilterStates { get; set; }
		public abstract class filterStates : PX.Data.BQL.BqlBool.Field<filterStates> { }
		#endregion
	}
}
