using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.SO;
using PX.Objects.SO.POCreateExt;

namespace PX.Objects.FS
{
	public class SM_POCreate : PXGraphExtension<POCreateSOExtension, POCreate>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();

		public override void Initialize()
		{
			base.Initialize();

			Base.FixedDemand.Join<
				LeftJoin<FSServiceOrder, On<FSServiceOrder.noteID.IsEqual<POFixedDemand.refNoteID>>,
				LeftJoin<FSSODetFSSODetSplit, On<
					FSSODetFSSODetSplit.planID.IsEqual<POFixedDemand.planID>.
					And<FSSODetFSSODetSplit.srvOrdType.IsEqual<FSServiceOrder.srvOrdType>>.
					And<FSSODetFSSODetSplit.refNbr.IsEqual<FSServiceOrder.refNbr>>>>>
				>();
			Base.FixedDemand.WhereAnd<Where<
				Brackets<
					FSServiceOrder.customerID.IsEqual<SOxPOCreateFilter.customerID.FromCurrent>.
					Or<SOxPOCreateFilter.customerID.FromCurrent.IsNull>.
					Or<FSServiceOrder.refNbr.IsNull>>.
				And<
					FSServiceOrder.srvOrdType.IsEqual<FSxPOCreateFilter.srvOrdType.FromCurrent>.
					Or<FSxPOCreateFilter.srvOrdType.FromCurrent.IsNull>>.
				And<
					FSServiceOrder.refNbr.IsEqual<FSxPOCreateFilter.serviceOrderRefNbr.FromCurrent>.
					Or<FSxPOCreateFilter.serviceOrderRefNbr.FromCurrent.IsNull>>
			>>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Service Order Nbr.", Visible = false)]
		protected virtual void _(Events.CacheAttached<FSServiceOrder.refNbr> e) { }

		/// Overrides <seealso cref="POCreate.GetFixedDemandFieldScope"/>
		[PXOverride]
		public IEnumerable<Type> GetFixedDemandFieldScope(
			Func<IEnumerable<Type>> base_GetFixedDemandFieldScope)
		{
			return base_GetFixedDemandFieldScope().Concat(new[]
			{
				typeof(FSServiceOrder.srvOrdType),
				typeof(FSServiceOrder.refNbr),
				typeof(FSServiceOrder.customerID),
				typeof(FSServiceOrder.projectID),
				typeof(FSServiceOrder.noteID),
				typeof(FSSODetFSSODetSplit), // quite small DAC
			});
		}

		/// Overrides <seealso cref="POCreate.EnumerateAndPrepareFixedDemands(PXResultset{POFixedDemand})"/>
		[PXOverride]
		public IEnumerable EnumerateAndPrepareFixedDemands(PXResultset<POFixedDemand> fixedDemands,
			Func<PXResultset<POFixedDemand>, IEnumerable> base_EnumerateAndPrepareFixedDemands)
		{
			HashSet<long> planIDList = GetServicePlanIDs();

			foreach (PXResult<POFixedDemand> rec in base_EnumerateAndPrepareFixedDemands(fixedDemands))
			{
				var demand = PXResult.Unwrap<POFixedDemand>(rec);
				if (planIDList?.Contains(demand.PlanID.Value) == true)
					demand.Selected = true;

				yield return rec;
			}
		}

		/// Overrides <seealso cref="POCreate.EnumerateAndPrepareFixedDemandRow"/>
		[PXOverride]
		public void EnumerateAndPrepareFixedDemandRow(PXResult<POFixedDemand> record,
			Action<PXResult<POFixedDemand>> base_EnumerateAndPrepareFixedDemandRow)
		{
			base_EnumerateAndPrepareFixedDemandRow(record);

			var demand = PXResult.Unwrap<POFixedDemand>(record);

			var fsServiceOrderRow = PXResult.Unwrap<FSServiceOrder>(record);
			if (fsServiceOrderRow != null
				&& string.IsNullOrEmpty(fsServiceOrderRow.RefNbr) == false)
			{
				var soPart = demand.GetExtension<POFixedDemand, SOxPOFixedDemand>();
				soPart.SalesCustomerID = fsServiceOrderRow.CustomerID;

				var fsSODetRow = PXResult.Unwrap<FSSODetFSSODetSplit>(record);
				if (fsSODetRow != null
					&& string.IsNullOrEmpty(fsSODetRow.RefNbr) == false)
				{
					var soLineRow = PXResult.Unwrap<SOLine>(record);
					soLineRow.UnitPrice = fsSODetRow.UnitPrice;
					soLineRow.UOM = fsSODetRow.UOM;
				}

				demand.DemandProjectID = fsServiceOrderRow.ProjectID;
				demand.NoteID = fsServiceOrderRow.NoteID;
			}
		}

		/// Overrides <seealso cref="POCreate.GetSorterString"/>
		[PXOverride]
		public string GetSorterString(PXResult<POFixedDemand> record,
			Func<PXResult<POFixedDemand>, string> base_GetSorterString)
		{
			var demand = PXResult.Unwrap<POFixedDemand>(record);
			if (demand.PlanType == INPlanConstants.PlanF6)
			{
				FSSODet row =
					SelectFrom<FSSODet>.
					InnerJoin<FSSODetSplit>.On<
						FSSODet.lineNbr.IsEqual<FSSODetSplit.lineNbr>.
						And<FSSODet.srvOrdType.IsEqual<FSSODetSplit.srvOrdType>>.
						And<FSSODet.refNbr.IsEqual<FSSODetSplit.refNbr>>>.
					Where<FSSODetSplit.planID.IsEqual<@P.AsLong>>.
					View.Select(Base, demand.PlanID);

				return row == null ? String.Empty : string.Format("{0}.{1}.{2:D7}", row.SrvOrdType, row.RefNbr, row.SortOrder ?? 0);
			}
			else
			{
				return base_GetSorterString(record);
			}
		}

		public HashSet<long> GetServicePlanIDs()
		{
			if (Base.Filter.Current != null)
			{
				FSxPOCreateFilter filterExt = Base.Filter.Cache.GetExtension<FSxPOCreateFilter>(Base.Filter.Current);

				if (string.IsNullOrEmpty(filterExt.AppointmentRefNbr) == false
					&& string.IsNullOrEmpty(filterExt.SrvOrdType) == false)
				{
					return
						SelectFrom<FSSODetSplit>.
						InnerJoin<FSAppointmentDet>.On<
							FSAppointmentDet.srvOrdType.IsEqual<FSSODetSplit.srvOrdType>.
							And<FSAppointmentDet.origSrvOrdNbr.IsEqual<FSSODetSplit.refNbr>>.
							And<FSAppointmentDet.origLineNbr.IsEqual<FSSODetSplit.lineNbr>>>.
						Where<FSAppointmentDet.srvOrdType.IsEqual<@P.AsString.ASCII>.
							And<FSAppointmentDet.refNbr.IsEqual<@P.AsString>>.
							And<FSSODetSplit.completed.IsEqual<False>>>.
						View.Select(Base, filterExt.SrvOrdType, filterExt.AppointmentRefNbr)
						.RowCast<FSSODetSplit>().Select(x => x.PlanID.Value).ToHashSet();
				}
			}

			return null;
		}

		/// Overrides <seealso cref="POCreate.TryRedirectToRelatedDocument(Guid?)"/>
		[PXOverride]
		public void TryRedirectToRelatedDocument(Guid? refNoteID,
			Action<Guid?> base_TryRedirectToRelatedDocument)
		{
			FSServiceOrder doc = SelectFrom<FSServiceOrder>.Where<FSServiceOrder.noteID.IsEqual<@P.AsGuid>>.View.Select(Base, refNoteID);

			if (doc != null)
			{
				ServiceOrderEntry graph = PXGraph.CreateInstance<ServiceOrderEntry>();
				graph.ServiceOrderRecords.Current = graph.ServiceOrderRecords.Search<FSServiceOrder.refNbr>(doc.RefNbr, doc.SrvOrdType);
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
			}

			base_TryRedirectToRelatedDocument(refNoteID);
		}
	}
}
