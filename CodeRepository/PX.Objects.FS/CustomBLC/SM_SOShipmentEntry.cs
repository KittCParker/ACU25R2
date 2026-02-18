using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;
using PX.Objects.SO.GraphExtensions.SOShipmentEntryExt;

namespace PX.Objects.FS
{
	public class SM_SOShipmentEntry : PXGraphExtension<CreateShipmentExtension, SOShipmentEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

        public delegate void CreateShipmentDelegate(CreateShipmentArgs args);

        /// Overrides <seealso cref="CreateShipmentExtension.CreateShipment(CreateShipmentArgs)"/>
        [PXOverride]
        public void CreateShipment(CreateShipmentArgs args,
            CreateShipmentDelegate base_CreateShipment) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            ValidatePostBatchStatus(PXDBOperation.Update, ID.Batch_PostTo.SO, args.Order.OrderType, args.Order.OrderNbr);
            base_CreateShipment(args);
        }

		public delegate void ResortStockForShipmentDelegate(SOShipLine newline, List<PXResult> resultset);

		/// Overrides <seealso cref="CreateShipmentExtension.ResortStockForShipment(SOShipLine, List{PXResult})"/>
		[PXOverride]
		public void ResortStockForShipment(SOShipLine newline, List<PXResult> resultset,
			ResortStockForShipmentDelegate base_ResortStockForShipment)
		{
			base_ResortStockForShipment(newline, resultset);

			var locationID = GetLocationFromServiceDocument(newline, out string message);
			if (locationID != null)
			{
				var listOrderedByServiceLocationID = resultset.OrderByDescending(
				r => PXResult.Unwrap<INLocation>(r).LocationID == locationID).ToList();
				resultset.Clear();
				resultset.AddRange(listOrderedByServiceLocationID);
			}
		}

		#region Event handlers

		protected virtual void _(Events.RowSelecting<SOShipment> e)
		{
			if (e.Row == null)
				return;

			FSxSOShipment ext = e.Row.GetExtension<FSxSOShipment>();

			using (new PXConnectionScope())
			{
				ext.IsFSRelated = PXSelectJoin<SOOrderType,
										InnerJoin<SOOrderShipment, On<SOOrderType.orderType, Equal<SOOrderShipment.orderType>>>,
										Where<SOOrderShipment.shipmentType, Equal<Required<SOShipment.shipmentType>>,
											And<SOOrderShipment.shipmentNbr, Equal<Required<SOShipment.shipmentNbr>>,
											And<FSxSOOrderType.enableFSIntegration, Equal<True>>>>>
									.SelectWindowed(Base, 0, 1, e.Row.ShipmentType, e.Row.ShipmentNbr)?
									.RowCast<SOOrderType>()
									.Any();
			}
		}

		protected virtual void _(Events.RowSelected<SOShipLine> e)
		{
			if (e.Row == null) return;

			ShowOrHideWarningForLocation(e.Cache, e.Row);
		}

		private void ShowOrHideWarningForLocation(PXCache cache, SOShipLine line)
		{
			FSxSOShipLine shipLineExt = Base.Transactions.Cache.GetExtension<FSxSOShipLine>(line);
			if (shipLineExt == null) return;

			if (shipLineExt.IsLocationDifferent == null) //to select only once
			{
				InventoryItem item = InventoryItem.PK.Find(Base, line.InventoryID);
				int? serviceLocationID = GetLocationFromServiceDocument(line, out string serviceDocRefNbr);
				shipLineExt.IsLocationDifferent = serviceLocationID.HasValue && serviceLocationID != line.LocationID;
				shipLineExt.ServiceDocRefNbr = serviceDocRefNbr;
				shipLineExt.InventoryCD = item.InventoryCD;
			}

			string error = shipLineExt.ServiceDocRefNbr == null ?
				null : PXLocalizer.LocalizeFormat(TX.Warning.LocationDiffersFromServiceDocument, shipLineExt.InventoryCD.Trim(), shipLineExt.ServiceDocRefNbr);
			string currentError = PXUIFieldAttribute.GetWarning<SOShipLine.locationID>(cache, line);
			if (shipLineExt.IsLocationDifferent == true)
			{
				if (string.IsNullOrEmpty(currentError))
					Base.Transactions.Cache.RaiseExceptionHandling<SOShipLine.locationID>(line, line.LocationID,
						new PXSetPropertyException(line, error, PXErrorLevel.RowWarning));
			}
			else
			{
				if (!string.IsNullOrEmpty(currentError) && currentError == error)
					Base.Transactions.Cache.RaiseExceptionHandling<SOShipLine.locationID>(line, line.LocationID, null);
			}
		}

		private int? GetLocationFromServiceDocument(SOShipLine shipLine, out string serviceDocRefNbr)
		{
			int? result = null;
			serviceDocRefNbr = null;
			var soLine = SOLine.PK.Find(Base, shipLine.OrigOrderType, shipLine.OrigOrderNbr, shipLine.OrigLineNbr);
			FSxSOLine soLineExt = Base.Caches[typeof(SOLine)].GetExtension<FSxSOLine>(soLine);

			if (soLineExt?.AppointmentRefNbr != null)
			{
				FSAppointmentDet apptDet = FSAppointmentDet.PK.Find(Base, soLineExt.SrvOrdType, soLineExt.AppointmentRefNbr, soLineExt.AppointmentLineNbr);
				result = apptDet?.LocationID;
				serviceDocRefNbr = soLineExt.AppointmentRefNbr;
			}
			else if (soLineExt?.ServiceOrderRefNbr != null)
			{
				FSSODet soDet = FSSODet.PK.Find(Base, soLineExt.SrvOrdType, soLineExt.ServiceOrderRefNbr, soLineExt.ServiceOrderLineNbr);
				result = soDet?.LocationID;
				serviceDocRefNbr = soLineExt.ServiceOrderRefNbr;
			}
			return result;
		}

		protected virtual void _(Events.FieldUpdated<SOShipLine.locationID> e)
		{
			if (e.Row == null) return;

			ClearLocationFlag(e.Row);
		}

		private void ClearLocationFlag(object line)
		{
			FSxSOShipLine shipLineExt = Base.Transactions.Cache.GetExtension<FSxSOShipLine>(line);
			if (shipLineExt == null) return;

			shipLineExt.IsLocationDifferent = null;
		}
		#endregion

		#region Validations
		public virtual void ValidatePostBatchStatus(PXDBOperation dbOperation, string postTo, string createdDocType, string createdRefNbr)
        {
            DocGenerationHelper.ValidatePostBatchStatus<SOShipment>(Base, dbOperation, postTo, createdDocType, createdRefNbr);
        }
        #endregion
    }
}
