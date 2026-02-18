using PX.Data;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.EP;
using static PX.Objects.SO.SOPickingWorksheet.worksheetType;
using System.Collections.Generic;
using System.Collections;
using System.Linq;

namespace PX.Objects.FS
{
    public class SrvManagementEmployeeMaint : PXGraph<SrvManagementEmployeeMaint>
    {
        public PXSelectJoin<BAccountStaffMember,
               LeftJoin<Vendor,
                   On<Vendor.bAccountID, Equal<BAccountStaffMember.bAccountID>, 
                   And<Vendor.vStatus, NotEqual<VendorStatus.inactive>>>,
               LeftJoin<EPEmployee,
                  On<EPEmployee.bAccountID, Equal<BAccountStaffMember.bAccountID>,
                  And<EPEmployee.vStatus, NotEqual<VendorStatus.inactive>>>,
               InnerJoin<Contact,
                   On<Contact.contactID, Equal<BAccountStaffMember.defContactID>>>>>,
               Where<
                   FSxEPEmployee.sDEnabled, Equal<True>,
                   Or<FSxVendor.sDEnabled, Equal<True>>>>               
               SrvManagementStaffRecords;

        public SrvManagementEmployeeMaint() 
        {
            PXUIFieldAttribute.SetDisplayName<BAccountStaffMember.acctCD>(SrvManagementStaffRecords.Cache, TX.CustomTextFields.STAFF_MEMBER_ID);
            PXUIFieldAttribute.SetDisplayName<BAccountStaffMember.acctName>(SrvManagementStaffRecords.Cache, TX.CustomTextFields.STAFF_MEMBER_NAME);
        }

        #region Actions

        public PXAction<BAccountStaffMember> addEmployee;
        [PXButton]
        [PXUIField(DisplayName = "Add Employee", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        public virtual void AddEmployee()
        {
            var graphEmployeeMaint = PXGraph.CreateInstance<EmployeeMaint>();
            graphEmployeeMaint.Insert.Press();

			FSxEPEmployee fsxEPEmployeeRow = graphEmployeeMaint.Employee.Cache.GetExtension<FSxEPEmployee>(graphEmployeeMaint.Employee.Current);
            fsxEPEmployeeRow.SDEnabled = true;
            
            throw new PXRedirectRequiredException(graphEmployeeMaint, null) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
        }

		public PXAction<BAccountStaffMember> addVendor;
        [PXButton]
        [PXUIField(DisplayName = "Add Vendor", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        public virtual void AddVendor()
        {
			var graphVendorMaint = PXGraph.CreateInstance<VendorMaint>();
			graphVendorMaint.Insert.Press();

			FSxVendor fsxVendorRow = graphVendorMaint.CurrentVendor.Cache.GetExtension<FSxVendor>(graphVendorMaint.CurrentVendor.Current);
			fsxVendorRow.SDEnabled = true;

			throw new PXRedirectRequiredException(graphVendorMaint, null) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
		}        
        #endregion
    }
}
