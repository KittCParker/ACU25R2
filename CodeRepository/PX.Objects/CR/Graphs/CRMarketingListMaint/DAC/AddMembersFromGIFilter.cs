using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CM;

namespace PX.Objects.CR.CRMarketingListMaint_Extensions
{
	[PXHidden]
	public class AddMembersFromGIFilter : PXBqlTable, IBqlTable
	{
		#region GIDesignID

		// Acuminator disable once PX1030 PXDefaultIncorrectUse [required filter]]
		[PXGuid]
		[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
		[PXUIField(DisplayName = "Generic Inquiry")]
		[ContactGISelector]
		public Guid? GIDesignID { get; set; }
		public abstract class gIDesignID : BqlGuid.Field<CRMarketingList.gIDesignID> { }

		#endregion

		#region SharedGIFilter

		[PXGuid]
		[PXUIField(DisplayName = "Shared Filter")]
		[FilterList(typeof(AddMembersFromGIFilter.gIDesignID), IsSiteMapIdentityScreenID = false, IsSiteMapIdentityGIDesignID = true)]
		[PXFormula(typeof(Default<AddMembersFromGIFilter.gIDesignID>))]
		public virtual Guid? SharedGIFilter { get; set; }
		public abstract class sharedGIFilter : BqlGuid.Field<CRMarketingList.sharedGIFilter> { }

		#endregion
	}
}
