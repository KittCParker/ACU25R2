using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.SO
{
	public class SOOrchestrationPlanMaint : PXGraph<SOOrchestrationPlanMaint, SOOrchestrationPlan>
	{
		#region Views

		[PXCopyPasteHiddenFields(typeof(SOOrchestrationPlan.sourceSiteID),
								typeof(SOOrchestrationPlan.shippingZoneID),
								typeof(SOOrchestrationPlan.includeSourceWarehouse))]
		public SelectFrom<SOOrchestrationPlan>.View OrchestrationPlan;

		public SelectFrom<SOOrchestrationPlanLine>
					.Where<SOOrchestrationPlanLine.planID.IsEqual<SOOrchestrationPlan.planID.FromCurrent>>
					.View OrchestrationPlanLines;

		public SelectFrom<SOLine>
					.Where<SOLine.orchestrationPlanID
						.IsEqual<SOOrchestrationPlan.planID.FromCurrent>>
					.View OrchestratedOrderLines;
		#endregion

		#region Events
		public void _(Events.FieldUpdated<SOOrchestrationPlan, SOOrchestrationPlan.sourceSiteID> e)
		{
			if (e.Row != null)
				IncludeSourceWarehouseForFieldEvents();
		}

		public void _(Events.FieldVerifying<SOOrchestrationPlan, SOOrchestrationPlan.sourceSiteID> e)
		{
			if (!(e.Row is SOOrchestrationPlan row) || e.NewValue == null || row.IsActive == false) return;

			int? newSiteID = (int?)e.NewValue;
			SOOrchestrationPlan plan = SelectFrom<SOOrchestrationPlan>
											.Where<SOOrchestrationPlan.sourceSiteID.IsEqual<@P.AsInt>
												.And<SOOrchestrationPlan.strategy.IsEqual<OrchestrationStrategies.warehousePriority>>
												.And<SOOrchestrationPlan.isActive.IsEqual<True>>
												.And<SOOrchestrationPlan.planID.IsNotEqual<@P.AsString>>>
											.View.Select(this, newSiteID, row.PlanID)
											.FirstOrDefault();

			if (plan != null)
			{
				string newSiteCD;

				if (e.OldValue != null)
				{
					e.NewValue = INSite.PK.Find(this, (Int32?)e.OldValue).SiteCD;
					newSiteCD = INSite.PK.Find(this, newSiteID).SiteCD;
				}
				else
				{
					e.NewValue = newSiteCD = INSite.PK.Find(this, newSiteID).SiteCD;
				}

				throw new PXSetPropertyException<SOOrchestrationPlan.sourceSiteID>
								(Messages.PlanWithSourceWarehouseAlreadyExist, PXErrorLevel.Error, newSiteCD, plan.PlanID);
			}
		}

		public void _(Events.FieldVerifying<SOOrchestrationPlan, SOOrchestrationPlan.isActive> e)
		{
			if (e.Row == null || (e.Row != null && (bool)e?.NewValue == false))
				return;

			bool? error = false;

			if (e.Row.Strategy == OrchestrationStrategies.WarehousePriority)
			{
				INSite site = INSite.PK.Find(this, e.Row.SourceSiteID);
				error = !site?.Active;
			}

			if (error != true)
			{
				var plan = SelectFrom<SOOrchestrationPlanLine>.
								InnerJoin<INSite>
									.On<SOOrchestrationPlanLine.targetSiteID.IsEqual<INSite.siteID>>
								.Where<INSite.active.IsEqual<False>
									.And<SOOrchestrationPlanLine.planID.IsEqual<SOOrchestrationPlan.planID.FromCurrent>>>
										.View.Select(this).FirstOrDefault();

				error = (plan != null);
			}

			if (error == true)
				throw new PXSetPropertyException<SOOrchestrationPlan.isActive>(Messages.CannotActivateOrchestrationPlan, PXErrorLevel.Error);
		}

		public void _(Events.FieldVerifying<SOOrchestrationPlan, SOOrchestrationPlan.shippingZoneID> e)
		{
			if (!(e.Row is SOOrchestrationPlan row) || e.NewValue == null || row.IsActive == false) return;

			string shippingZoneID = e.NewValue as string;

			SOOrchestrationPlan plan = SelectFrom<SOOrchestrationPlan>
											.Where<SOOrchestrationPlan.shippingZoneID.IsEqual<@P.AsString>
												.And<SOOrchestrationPlan.strategy.IsEqual<OrchestrationStrategies.destinationPriority>>
												.And<SOOrchestrationPlan.isActive.IsEqual<True>>
												.And<SOOrchestrationPlan.planID.IsNotEqual<@P.AsString>>>
											.View.Select(this, shippingZoneID, row.PlanID)
											.FirstOrDefault();

			if (plan != null)
				throw new PXSetPropertyException<SOOrchestrationPlan.shippingZoneID>(Messages.PlanWithZoneAlreadyExist,
																			PXErrorLevel.Error, shippingZoneID, plan.PlanID);
		}

		public void _(Events.FieldDefaulting<SOOrchestrationPlanLine, SOOrchestrationPlanLine.priority> e)
		{
			if (e.Row != null && e.Row.TargetSiteID != null)
			{
				e.NewValue = GetPriority(e.Row); ;
				e.Cancel = true;
			}
		}

		public void _(Events.RowInserted<SOOrchestrationPlanLine> e)
		{
			if ((e.Row is SOOrchestrationPlanLine row))
				IncludeSourceWarehouseForRowEvents();
		}

		public void _(Events.RowDeleted<SOOrchestrationPlanLine> e)
		{
			if (!(e.Row is SOOrchestrationPlanLine row)) return;
			IncludeSourceWarehouseForRowEvents();
		}

		public void _(Events.RowUpdated<SOOrchestrationPlanLine> e)
		{
			if (e.Row != null && e.Row.TargetSiteID != null)
				IncludeSourceWarehouseForRowEvents();
		}

		protected virtual void BeforePersist(PXGraph graph)
		{
			SOOrchestrationPlan row = OrchestrationPlan.Current;

			if (row == null)
				return;

			if (row.Strategy == OrchestrationStrategies.DestinationPriority && row.IsActive == true)
			{
				SOOrchestrationPlan plan = SelectFrom<SOOrchestrationPlan>
												.Where<SOOrchestrationPlan.shippingZoneID.IsEqual<@P.AsString>
													.And<SOOrchestrationPlan.strategy.IsEqual<OrchestrationStrategies.destinationPriority>>
													.And<SOOrchestrationPlan.isActive.IsEqual<True>>
													.And<SOOrchestrationPlan.planID.IsNotEqual<@P.AsString>>>
												.View.Select(this, row.ShippingZoneID, row.PlanID)
												.FirstOrDefault();

				if (plan != null)
				{
					OrchestrationPlan.Cache.RaiseExceptionHandling<SOOrchestrationPlan.shippingZoneID>(row, row.ShippingZoneID,
								new PXSetPropertyException<SOOrchestrationPlan.shippingZoneID>
									(Messages.PlanWithZoneAlreadyExist, PXErrorLevel.Error, row.ShippingZoneID, row.PlanID));
					return;
				}
			}

			if (row.Strategy == OrchestrationStrategies.WarehousePriority && row.IsActive == true)
			{
				SOOrchestrationPlan plan = SelectFrom<SOOrchestrationPlan>
												.Where<SOOrchestrationPlan.sourceSiteID.IsEqual<@P.AsInt>
													.And<SOOrchestrationPlan.strategy.IsEqual<OrchestrationStrategies.warehousePriority>>
													.And<SOOrchestrationPlan.isActive.IsEqual<True>>
													.And<SOOrchestrationPlan.planID.IsNotEqual<@P.AsString>>>
												.View.Select(this, row.SourceSiteID, row.PlanID)
												.FirstOrDefault();

				if (plan != null)
				{
					string siteCD = INSite.PK.Find(this, row.SourceSiteID).SiteCD;
					OrchestrationPlan.Cache.RaiseExceptionHandling<SOOrchestrationPlan.sourceSiteID>(row, siteCD,
							new PXSetPropertyException<SOOrchestrationPlan.sourceSiteID>
								(Messages.PlanWithSourceWarehouseAlreadyExist, PXErrorLevel.Error, siteCD, row.PlanID));
					return;
				}
			}

			var duplicateLines = OrchestrationPlanLines.Select().RowCast<SOOrchestrationPlanLine>().AsEnumerable()
											.GroupBy(l => l.Priority)
											.Where(l => l.Count() > 1).SelectMany(g => g);

			if (duplicateLines.Any())
			{
				IEnumerable planLines = OrchestrationPlanLines.Cache.Updated
													.Concat_(OrchestrationPlanLines.Cache.Inserted);

				foreach (SOOrchestrationPlanLine line in planLines)
				{
					if (duplicateLines.Any(l => l.Priority == line.Priority))
					{
						OrchestrationPlanLines.Cache.RaiseExceptionHandling<SOOrchestrationPlanLine.priority>(line, line.Priority,
							new PXSetPropertyException(line, Messages.PriorityCannotBeDuplicated, PXErrorLevel.Error));
						return;
					}
				}
			}
		}

		public void _(Events.RowSelected<SOOrchestrationPlan> e)
		{
			if (e.Row == null)
				return;

			bool isEnabled = OrchestratedOrderLines.SelectSingle() == null;

			PXUIFieldAttribute.SetEnabled<SOOrchestrationPlan.strategy>(e.Cache, e.Row, isEnabled);
			PXUIFieldAttribute.SetEnabled<SOOrchestrationPlan.sourceSiteID>(e.Cache, e.Row, isEnabled);
			PXUIFieldAttribute.SetEnabled<SOOrchestrationPlan.shippingZoneID>(e.Cache, e.Row, isEnabled);
			PXUIFieldAttribute.SetEnabled<SOOrchestrationPlan.includeSourceWarehouse>(e.Cache, e.Row, isEnabled);

			OrchestrationPlanLines.AllowInsert = isEnabled;
			OrchestrationPlanLines.AllowUpdate = isEnabled;
			OrchestrationPlanLines.AllowDelete = isEnabled;
		}

		public void _(Events.RowDeleting<SOOrchestrationPlan> e)
		{
			if (e.Row != null && OrchestratedOrderLines.SelectSingle() != null)
				throw new PXSetPropertyException(e.Row, Messages.CannotDeleteOrchestrationPlan);
		}

		public void _(Events.RowInserted<SOOrchestrationPlan> e)
		{
			if (!(e.Row is SOOrchestrationPlan row)) return;

			AddOrReviewSourceWarehouse(row.SourceSiteID, row.IncludeSourceWarehouse);

			if (row.Strategy == OrchestrationStrategies.WarehousePriority)
				PXUIFieldAttribute.SetError<SOOrchestrationPlan.shippingZoneID>(e.Cache, row, null);
			else if (row.Strategy == OrchestrationStrategies.DestinationPriority)
				PXUIFieldAttribute.SetError<SOOrchestrationPlan.sourceSiteID>(e.Cache, row, null);
		}

		public void _(Events.RowUpdated<SOOrchestrationPlan> e)
		{
			if (!(e.Row is SOOrchestrationPlan row)) return;

			AddOrReviewSourceWarehouse(row.SourceSiteID, row.IncludeSourceWarehouse);

			if (row.Strategy == OrchestrationStrategies.WarehousePriority)
				PXUIFieldAttribute.SetError<SOOrchestrationPlan.shippingZoneID>(e.Cache, row, null);
			else if (row.Strategy == OrchestrationStrategies.DestinationPriority)
				PXUIFieldAttribute.SetError<SOOrchestrationPlan.sourceSiteID>(e.Cache, row, null);
		}

		#endregion

		#region Methods

		public SOOrchestrationPlanMaint()
		{
			OnBeforePersist += BeforePersist;
		}

		protected virtual void IncludeSourceWarehouseForRowEvents()
		{
			SOOrchestrationPlan current = OrchestrationPlan.Current;
			int? sourceSiteID = current.SourceSiteID;
			var currentCopy = PXCache<SOOrchestrationPlan>.CreateCopy(current);

			if (!sourceSiteID.HasValue)
			{
				currentCopy.IncludeSourceWarehouse = false;
				OrchestrationPlan.Cache.Update(currentCopy);
				return;
			}

			SOOrchestrationPlanLine record = OrchestrationPlanLines.Select<SOOrchestrationPlanLine>().AsEnumerable()
											   .Where(i => i.TargetSiteID == sourceSiteID)
											   .FirstOrDefault();

			if (record != null)
				currentCopy.IncludeSourceWarehouse = true;
			else
				currentCopy.IncludeSourceWarehouse = false;

			OrchestrationPlan.Cache.Update(currentCopy);
		}

		protected virtual void IncludeSourceWarehouseForFieldEvents()
		{
			SOOrchestrationPlan current = OrchestrationPlan.Current;
			int? sourceSiteID = current.SourceSiteID;

			if (!sourceSiteID.HasValue)
			{
				OrchestrationPlan.Cache.SetValueExt<SOOrchestrationPlan.includeSourceWarehouse>(current, false);
				return;
			}

			SOOrchestrationPlanLine record = OrchestrationPlanLines.Select<SOOrchestrationPlanLine>()
											   .Where(i => i.TargetSiteID == sourceSiteID)
											   .FirstOrDefault();

			if (record != null)
				OrchestrationPlan.Cache.SetValueExt<SOOrchestrationPlan.includeSourceWarehouse>(current, true);
			else
				OrchestrationPlan.Cache.SetValueExt<SOOrchestrationPlan.includeSourceWarehouse>(current, false);

		}

		protected virtual void AddOrReviewSourceWarehouse(int? sourceWarehouse, bool? includeSourceWarehouse)
		{
			List<SOOrchestrationPlanLine> records = OrchestrationPlanLines.Select<SOOrchestrationPlanLine>().AsEnumerable()
															.Where(i => i.TargetSiteID == sourceWarehouse || i.Priority == 0)
															.RowCast<SOOrchestrationPlanLine>().ToList();

			if (!records.Any() && sourceWarehouse != null && includeSourceWarehouse == true)
			{
				OrchestrationPlanLines.Cache.Insert(new SOOrchestrationPlanLine
				{
					TargetSiteID = sourceWarehouse,
					Priority = 0
				});
			}
			else
			{
				if (!records.Any()) return;

				SOOrchestrationPlanLine newSourceWarehouse = records.Where(w => w.Priority == 0).FirstOrDefault();
				SOOrchestrationPlanLine oldSourceWarehouse = records.Where(w => w.TargetSiteID == sourceWarehouse).FirstOrDefault();

				if (newSourceWarehouse != null && newSourceWarehouse.Priority == 0
					&& (includeSourceWarehouse == false || includeSourceWarehouse == null || records.Count() == 2))
				{
					OrchestrationPlanLines.Cache.Delete(newSourceWarehouse);
				}
				else if (oldSourceWarehouse != null && oldSourceWarehouse.Priority != 0 && includeSourceWarehouse == true)
				{
					oldSourceWarehouse.Priority = 0;
					OrchestrationPlanLines.Cache.Update(oldSourceWarehouse);
				}
			}

			OrchestrationPlanLines.View.RequestRefresh();
		}

		protected virtual int GetPriority(SOOrchestrationPlanLine row)
		{
			SOOrchestrationPlan current = OrchestrationPlan.Current;

			if (row.TargetSiteID == current.SourceSiteID)
				return 0;

			if (row.Priority >= 1)
				return row.Priority.Value;

			SOOrchestrationPlanLine lastItem = OrchestrationPlanLines.Select().AsEnumerable()
														.RowCast<SOOrchestrationPlanLine>()
														.OrderBy(i => i.Priority).LastOrDefault();

			if (lastItem == null || lastItem.Priority == null)
				return 1;
			else
				return lastItem.Priority.Value + 1;
		}

		#endregion
	}
}
