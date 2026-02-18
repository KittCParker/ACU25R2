using PX.Data;
using PX.Objects.CS;
using PX.Objects.FS;
using System;

namespace PX.Objects.PM.TaxZoneExtension
{
	public class ServiceOrderEntryExt : ProjectRevenueTaxZoneExtension<ServiceOrderEntry>
	{
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Default<FSServiceOrder.projectID>))]
		protected virtual void _(Events.CacheAttached<FSServiceOrder.taxZoneID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBInt]
		[FSSrvOrdAddress2(typeof(Select<
			CR.Address,
			Where<True, Equal<False>>>))]
		protected virtual void _(Events.CacheAttached<FSServiceOrder.serviceOrderAddressID> e)
		{
		}

		public static bool IsActive()
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>())
				return false;

			ProjectSettingsManager settings = new ProjectSettingsManager();
			return settings.CalculateProjectSpecificTaxes;
		}

		protected override DocumentMapping GetDocumentMapping()
		{
			return new DocumentMapping(typeof(FSServiceOrder))
			{
				ProjectID = typeof(FSServiceOrder.projectID)
			};
		}

		protected override void SetDefaultShipToAddress(PXCache sender, Document row)
		{
			FSSrvOrdAddress2Attribute.DefaultRecord<FSServiceOrder.serviceOrderAddressID>(sender, row);
		}

		/// Overrides <seealso cref="ServiceOrderBase{TGraph, TPrimary}.GetDefaultTaxZone(int?, int?, int?, int?)"/>
		[PXOverride]
		public string GetDefaultTaxZone(int? billCustomerID, int? billLocationID, int? branchID, int? projectID,
			Func<int?, int?, int?, int?, string> base_GetDefaultTaxZone)
		{
			PMProject project = PMProject.PK.Find(Base, projectID);
			if (project != null && !string.IsNullOrEmpty(project.RevenueTaxZoneID))
			{
				return project.RevenueTaxZoneID;
			}
			else
			{
				return base_GetDefaultTaxZone(billCustomerID, billLocationID, branchID, projectID);
			}
		}
	}
}
