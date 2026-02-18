using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.AM.Attributes;

namespace PX.Objects.AM
{
    /// <summary>
    /// Manage creating the production event messages
    /// </summary>
    public class ProductionEventHelper
    {
        #region TRANSACTION EVENTS

        /// <summary>
        /// Convert a batch and production order id into a new production event record
        /// </summary>
        public static AMProdEvnt BuildTransactionEvent(AMBatch amBatch, AMProdItem prodOrdId)
        {
            if (amBatch == null)
            {
                throw new PXArgumentException(nameof(amBatch));
            }

            if (prodOrdId == null)
            {
                throw new PXArgumentException(nameof(prodOrdId));
            }

            var eventDescription = $"{AMDocType.GetDocTypeDesc(amBatch.DocType)} {Messages.GetLocal(Messages.Transaction)}";
            if (!string.IsNullOrWhiteSpace(amBatch.OrigBatNbr))
            {
                var eventDescritpionAddition = Messages.GetLocal(Messages.CreatedByDocTypeBatchNbr, AMDocType.GetDocTypeDesc(amBatch.OrigDocType), amBatch.OrigBatNbr);
                eventDescription = $"{eventDescription} {eventDescritpionAddition}";
            }

            return new AMProdEvnt
            {
                EventType = ProductionEventType.Transaction,
                Description = eventDescription,
                OrderType = prodOrdId.OrderType,
                ProdOrdID = prodOrdId.ProdOrdID,
                RefBatNbr = amBatch.BatNbr,
                RefDocType = amBatch.DocType
            };
        }

        /// <summary>
        /// Convert a batch and collection of production order keys into a list of new production event records
        /// </summary>
        public static List<AMProdEvnt> BuildTransactionEvents(AMBatch amBatch, params AMProdItem[] prodItemList)
        {

            if (amBatch == null)
            {
                return null;
            }

            var list = new List<AMProdEvnt>();

            foreach (var prodItem in prodItemList)
            {
                list.Add(BuildTransactionEvent(amBatch, prodItem));
            }

            return list;
        }

        #endregion

        #region STATUS EVENTS

        /// <summary>
        /// Convert a production status ID to the related production event type
        /// </summary>
        /// <param name="productionStatusID">ProductionOrderStatus</param>
        /// <returns>ProductionEventType</returns>
        public static int GetEventTypeFromProdStatusID(string productionStatusID)
        {
            switch (productionStatusID)
            {
                case ProductionOrderStatus.Planned:
                    return ProductionEventType.OrderResetToPlan;
                case ProductionOrderStatus.Released:
                    return ProductionEventType.OrderReleased;
                case ProductionOrderStatus.Completed:
                    return ProductionEventType.OrderCompleted;
                case ProductionOrderStatus.Cancel:
                    return ProductionEventType.OrderCancelled;
                case ProductionOrderStatus.Closed:
                    return ProductionEventType.OrderClosed;
            }

            //All other production status do not have a related event
            return ProductionEventType.Info; //General info event
        }

        /// <summary>
        /// Create, insert, and persist the new production status event
        /// </summary>
        public static AMProdEvnt InsertPersistStatusEvent(AMProdItem amProdItem, string oldStatusID, string newStatusID)
        {
            var graph = PXGraph.CreateInstance<PXGraph>();

            var newEvent = InsertStatusEvent(graph, amProdItem, oldStatusID, newStatusID);

            if (graph.IsDirty)
            {
                graph.Caches[typeof (AMProdEvnt)].Persist(PXDBOperation.Insert);
            }

            return newEvent;
        }

        /// <summary>
        /// Create and insert new production status events
        /// </summary>
        /// <param name="graph">calling graph</param>
        public static AMProdEvnt InsertStatusEvent(PXGraph graph, AMProdItem amProdItem, string oldStatusID,
            string newStatusID)
        {
            if (graph == null)
            {
                return null;
            }
			var prodItemCache = graph.Caches[typeof(AMProdItem)];
			var newEvent = BuildStatusEvent(prodItemCache, amProdItem, oldStatusID, newStatusID);

            if (newEvent != null)
            {
                SetCurrentProdItem(graph, newEvent);
                newEvent = (AMProdEvnt)graph.Caches[typeof (AMProdEvnt)].Insert(newEvent);
#if DEBUG
                AMDebug.TraceWriteMethodName(newEvent.DebuggerDisplay);
#endif
            }

            return newEvent;
        }

		/// <summary>
		/// Convert the new status change to a production event record
		/// </summary>
		/// <param name="amProdItem">Production Item Record</param>
		/// <param name="oldStatusID">Old ProductionOrderStatus</param>
		/// <param name="newStatusID">New ProductionOrderStatus</param>
		/// <returns></returns>
		[Obsolete("This method is deprecated. Use BuildStatusEvent(PXCache, AMProdItem, string, string) instead.")]
		public static AMProdEvnt BuildStatusEvent(AMProdItem amProdItem, string oldStatusID, string newStatusID)
        {
            if (amProdItem == null || string.IsNullOrWhiteSpace(oldStatusID) || string.IsNullOrWhiteSpace(newStatusID))
            {
                return null;
            }

            int eventType;
            if (oldStatusID == ProductionOrderStatus.Hold && newStatusID != ProductionOrderStatus.Hold)
            {
                eventType = ProductionEventType.OrderRemoveFromHold;
            }
            else if (oldStatusID != ProductionOrderStatus.Hold && newStatusID == ProductionOrderStatus.Hold)
            {
                eventType = ProductionEventType.OrderPlaceOnHold;
            }
            else
            {
                eventType = GetEventTypeFromProdStatusID(newStatusID);
            }

			return BuildStatusEvent(amProdItem, oldStatusID, newStatusID, eventType);
        }

		/// <summary>
		/// Creates a production status event based on the transition between the old and new status IDs.
		/// </summary>
		/// <remarks>This method determines the type of production event based on the transition between the old and
		/// new status IDs. For example, transitioning from "Hold" to another status generates an "Order Remove From Hold"
		/// event, while transitioning to "Hold" generates an "Order Place On Hold" event. If the transition does not involve
		/// "Hold", the event type is determined by the new status ID.</remarks>
		/// <param name="cache">The cache object associated with the production item. This is used to manage data operations.</param>
		/// <param name="amProdItem">The production item for which the status event is being created. Cannot be <see langword="null"/>.</param>
		/// <param name="oldStatusID">The previous status ID of the production item. Cannot be <see langword="null"/> or whitespace.</param>
		/// <param name="newStatusID">The new status ID of the production item. Cannot be <see langword="null"/> or whitespace.</param>
		/// <returns>A new <see cref="AMProdEvnt"/> object representing the status change event, or <see langword="null"/> if any of
		/// the input parameters are invalid.</returns>
        public static AMProdEvnt BuildStatusEvent(PXCache cache, AMProdItem amProdItem, string oldStatusID, string newStatusID)
        {
            if (amProdItem == null || string.IsNullOrWhiteSpace(oldStatusID) || string.IsNullOrWhiteSpace(newStatusID))
            {
                return null;
            }

            int eventType;
            if (oldStatusID == ProductionOrderStatus.Hold && newStatusID != ProductionOrderStatus.Hold)
            {
                eventType = ProductionEventType.OrderRemoveFromHold;
            }
            else if (oldStatusID != ProductionOrderStatus.Hold && newStatusID == ProductionOrderStatus.Hold)
            {
                eventType = ProductionEventType.OrderPlaceOnHold;
            }
            else
            {
                eventType = GetEventTypeFromProdStatusID(newStatusID);
            }

			return BuildStatusEvent(cache, amProdItem, oldStatusID, newStatusID, eventType);
        }

		[Obsolete("This method is deprecated. Use BuildStatusEvent(PXCache, AMProdItem, string, string, int) instead.")]
		public static AMProdEvnt BuildStatusEvent(AMProdItem amProdItem, string oldStatusID, string newStatusID, int eventType)
		{
			return new AMProdEvnt
			{
				EventType = eventType,
				Description = Messages.GetLocal(Messages.ProductionStatusFromTo,
					ProductionOrderStatus.GetStatusDescription(oldStatusID),
					ProductionOrderStatus.GetStatusDescription(newStatusID)),
				OrderType = amProdItem.OrderType,
				ProdOrdID = amProdItem.ProdOrdID
			};
		}

        /// <summary>
        /// Builds a production event record for a status change, using the provided cache, production item, old and new status IDs, and event type.
        /// </summary>
        /// <param name="cache">The PXCache instance.</param>
        /// <param name="amProdItem">The production item record.</param>
        /// <param name="oldStatusID">The previous production order status ID.</param>
        /// <param name="newStatusID">The new production order status ID.</param>
        /// <param name="eventType">The type of the production event.</param>
        /// <returns>A new <see cref="AMProdEvnt"/> instance representing the status change event.</returns>
        public static AMProdEvnt BuildStatusEvent(PXCache cache, AMProdItem amProdItem, string oldStatusID, string newStatusID, int eventType)
        {
            return new AMProdEvnt
            {
                EventType = eventType,
                Description = Messages.GetLocal(Messages.ProductionStatusFromTo,
				ProductionOrderStatus.GetStatusDescription(cache, oldStatusID),
				ProductionOrderStatus.GetStatusDescription(cache, newStatusID)),
                OrderType = amProdItem.OrderType,
                ProdOrdID = amProdItem.ProdOrdID
            };
        }

		#endregion

		private static void SetCurrentProdItem(PXGraph graph, IProdOrder order)
        {
            if (order?.OrderType == null)
            {
                return;
            }

            var current = (AMProdItem)graph.Caches[typeof(AMProdItem)]?.Current;
            if (current == null || current.OrderType != order.OrderType || current.ProdOrdID != order.ProdOrdID)
            {
				AMProdItem newRecord = PXSelect<AMProdItem, Where<AMProdItem.orderType, Equal<Required<AMProdItem.orderType>>,
					And<AMProdItem.prodOrdID, Equal<Required<AMProdItem.prodOrdID>>>>>.Select(graph, order.OrderType, order.ProdOrdID);
				graph.Caches[typeof(AMProdItem)].Current = newRecord;
#if DEBUG
				AMDebug.TraceWriteMethodName($"Set Current [{order.OrderType}:{order.ProdOrdID}] LineCntrEvnt = {((AMProdItem)graph.Caches[typeof(AMProdItem)]?.Current)?.LineCntrEvnt}");
#endif
                Common.Cache.AddCacheView<AMProdItem>(graph);
            }
        }

        public static AMProdEvnt InsertInformationEvent(PXGraph graph, string infoMessage, string prodOrdID, string orderType)
        {
            return InsertInformationEvent(graph, infoMessage, prodOrdID, orderType, true);
        }

        public static AMProdEvnt InsertInformationEvent(PXGraph graph, string infoMessage, string prodOrdID, string orderType, bool checkForDuplicate)
        {
            if (graph == null)
            {
                return null;
            }

            if (checkForDuplicate && ProdEventExist(graph, prodOrdID, orderType, ProductionEventType.Info, infoMessage))
            {
                return null;
            }

            var newEvent = BuildEvent(ProductionEventType.Info, infoMessage, prodOrdID, orderType);

            if (newEvent != null)
            {
                SetCurrentProdItem(graph, newEvent);
                newEvent = (AMProdEvnt)graph.Caches[typeof(AMProdEvnt)].Insert(newEvent);
            }

            return newEvent;
        }

		/// <summary>
		/// Insert a production order event
		/// </summary>
		/// <param name="graph">Graph Name</param>
		/// <param name="eventType">Type of event.<see cref="ProductionEventType"/></param>
		/// <param name="description">Description of the production order event</param>
		/// <param name="prodOrdID">Production order id</param>
		/// <param name="orderType">Production order type</param>
		/// <returns>AMProdEvnt</returns>
        public static AMProdEvnt InsertEvent(PXGraph graph, int eventType, string description, string prodOrdID, string orderType)
        {
            return InsertEvent(graph, eventType, description, prodOrdID, orderType, true);
        }

		/// <summary>
		/// Insert a production order event
		/// </summary>
		/// <param name="graph">Graph Name</param>
		/// <param name="eventType">Type of event.<see cref="ProductionEventType"/></param>
		/// <param name="description">Description of the production order event</param>
		/// <param name="prodOrdID">Production order id</param>
		/// <param name="orderType">Production order type</param>
		/// <param name="checkForDuplicate">Flag to check whether this event is already available</param>
		/// <returns>AMProdEvnt</returns>
        public static AMProdEvnt InsertEvent(PXGraph graph, int eventType, string description, string prodOrdID, string orderType, bool checkForDuplicate)
        {
            if (graph == null)
            {
                return null;
            }

            if (checkForDuplicate && ProdEventExist(graph, prodOrdID, orderType, eventType, description))
            {
                return null;
            }

            var newEvent = BuildEvent(eventType, description, prodOrdID, orderType);

            if (newEvent != null)
            {
                SetCurrentProdItem(graph, newEvent);
                newEvent = (AMProdEvnt)graph.Caches[typeof(AMProdEvnt)].Insert(newEvent);
            }

            return newEvent;
        }

        public static AMProdEvnt BuildEvent(int eventType, string eventDescription, AMProdItem amProdItem)
        {
            return BuildEvent(eventType, eventDescription, amProdItem, null);
        }

        public static AMProdEvnt BuildEvent(int eventType, string eventDescription, AMProdItem amProdItem, Guid? refNoteID)
        {
            if (amProdItem == null || string.IsNullOrWhiteSpace(amProdItem.ProdOrdID))
            {
                return null;
            }

            return BuildEvent(eventType, eventDescription, amProdItem.ProdOrdID, amProdItem.OrderType, refNoteID);
        }

        public static AMProdEvnt BuildEvent(int eventType, string eventDescription)
        {
            return new AMProdEvnt
            {
                EventType = eventType,
                Description = string.IsNullOrWhiteSpace(eventDescription)
                        ? ProductionEventType.GetEventTypeDescription(eventType)
                        : eventDescription
            };
        }

        public static AMProdEvnt BuildEvent(int eventType, string eventDescription, string prodOrdId, string orderType)
        {
            return BuildEvent(eventType, eventDescription, prodOrdId, orderType, null);
        }

        public static AMProdEvnt BuildEvent(int eventType, string eventDescription, string prodOrdId, string orderType, Guid? refNoteID)
        {
            if (string.IsNullOrWhiteSpace(prodOrdId) || string.IsNullOrWhiteSpace(orderType))
            {
                return null;
            }

            var newProdEvent = BuildEvent(eventType, eventDescription);
            newProdEvent.OrderType = orderType;
            newProdEvent.ProdOrdID = prodOrdId;
            newProdEvent.RefNoteID = refNoteID;
            return newProdEvent;
        }

        public static bool ProdEventExist(PXGraph graph, string prodOrdId, string orderType, int eventType, string eventDescription)
        {
            return GetAmProdEvnt(graph, prodOrdId, orderType, eventType, eventDescription) != null;
        }

        protected static AMProdEvnt GetAmProdEvnt(PXGraph graph, string prodOrdId, string orderType, int eventType, string eventDescription)
        {
            return PXSelect<AMProdEvnt,
                Where<AMProdEvnt.orderType, Equal<Required<AMProdEvnt.orderType>>,
                And<AMProdEvnt.prodOrdID, Equal<Required<AMProdEvnt.prodOrdID>>,
                    And <AMProdEvnt.eventType, Equal<Required<AMProdEvnt.eventType>>,
                        And<AMProdEvnt.description, Equal<Required<AMProdEvnt.description>>>>>>>.Select(graph, orderType, prodOrdId, eventType, eventDescription);
        }

        public static AMProdEvnt InsertReportPrintedEvent(PXGraph graph, AMProdItem amProdItem)
        {
            if (graph == null || amProdItem?.OrderType == null)
            {
                return null;
            }

            var newEvent = BuildEvent(ProductionEventType.ReportPrinted, null, amProdItem.ProdOrdID, amProdItem.OrderType);

            if (newEvent != null)
            {
                SetCurrentProdItem(graph, newEvent);
                newEvent = (AMProdEvnt)graph.Caches[typeof(AMProdEvnt)].Insert(newEvent);
            }

            return newEvent;
        }

        public static bool ValueChanged<TField>(PXCache cache, object row1, object row2, out string changeMsg)
            where TField : IBqlField
        {
            changeMsg = null;
            var value1 = cache.GetValue<TField>(row1);
            var value2 = cache.GetValue<TField>(row2);
            if (object.Equals(value1, value2))
            {
                return false;
            }

            changeMsg = Messages.GetLocal(Messages.FieldValueChanged, 
                PXUIFieldAttribute.GetDisplayName<TField>(cache),
                value1,
                value2);

            return true;
        }
    }
}
