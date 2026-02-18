using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;
using System;

namespace PX.Objects.PM.MaterialManagement
{
	public class SOShipmentEntryExt : PXGraphExtension<SO.GraphExtensions.SOShipmentEntryExt.CreateShipmentExtension, SOShipmentEntry>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.materialManagement>();
		}

		/// Overrides <seealso cref="SO.GraphExtensions.SOShipmentEntryExt.CreateShipmentExtension.CreateShipment(CreateShipmentArgs)"/>
		[PXOverride]
		public void CreateShipment(CreateShipmentArgs args,
			Action<CreateShipmentArgs> base_CreateShipment)
		{
			try
			{
				base_CreateShipment(args);
			}
			catch (SOShipmentException ex)
			{
				if (ex.Code == SOShipmentException.ErrorCode.NothingToShipTraced && ex.Item != null)
				{
					PMProject project = PMProject.PK.Find(Base, ex.Item.ProjectID);

					if (project.ContractID != ProjectDefaultAttribute.NonProject())
					{
						INSite site = INSite.PK.Find(Base, ex.Item.SiteID);
						throw new SOShipmentException(ex.Code, ex.Item, PM.Messages.NothingToShipTraced, ex.Item.OrderNbr, site.SiteCD.Trim(), project.ContractCD.Trim(), ex.Item.ShipDate?.ToShortDateString());
					}
					else
					{
						throw new SOShipmentException(ex.Code, ex.Item, SO.Messages.NothingToShipTraced, ex.Item.OrderType, ex.Item.OrderNbr, ex.Item.ShipDate);
					}
				}
				else
				{
					throw;
				}
			}
		}

	}
}
