using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.SO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.CS
{
	public class ShippingZoneDetailedMaint : PXGraph<ShippingZoneDetailedMaint, ShippingZone>
	{
		[PXImport(typeof(ShippingZone))]
		public PXSelect<ShippingZone> ShippingZones;

		public SelectFrom<ShippingZoneLine>
					.Where<ShippingZoneLine.zoneID.IsEqual<ShippingZone.zoneID.FromCurrent>>
					.OrderBy<ShippingZoneLine.lineNbr.Asc>
					.View ShippingZoneLines;

		[PXCopyPasteHiddenView]
		public PXFilter<CountryFilter> CountryFilter;

		[PXHidden]
		[PXCopyPasteHiddenView]
		public SelectFrom<State>.Where<State.countryID.IsEqual<CountryFilter.countryID.FromCurrent>>
								.View CountryStatesList;

		#region View Delegates
		public IEnumerable countryStatesList()
		{
			BqlCommand statesBQL = CountryStatesList.View.BqlSelect;
			
			List<object> stateList = ShippingZoneLines.Select().RowCast<ShippingZoneLine>()
											.Where(x => x.CountryID != null && x.StateID != null)
												.Select(x => x.StateID).ToList<object>();

			if (stateList.Any())
				statesBQL = statesBQL.WhereAnd(NotInHelper<State.stateID>.Create(stateList.Count));

			PXView statesView = new PXView(this, false, statesBQL);

			return statesView.SelectMulti(stateList.ToArray());
		}

		#endregion

		#region CacheAttached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[Country(DescriptionField = typeof(Country.description))]
		[PXUIField(DisplayName = "Country", Visible = true, Enabled = false)]
		public virtual void _(Events.CacheAttached<State.countryID> e) { }
		#endregion

		#region Actions
		public PXAction<ShippingZone> AddCountryStates;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = Messages.AddCountryState,
					MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
		public virtual IEnumerable addCountryStates(PXAdapter adapter)
		{

			if (CountryFilter.AskExt((graph, viewName) =>
			{
				CountryFilter.Cache.Clear();
				CountryStatesList.Cache.Clear();
				CountryFilter.Current.CountryID = ShippingZoneLines.Current?.CountryID;
			}) == WebDialogResult.OK)
			{
				addState(adapter);
			}
			else
				this.Cancel.Press();

			return adapter.Get();
		}

		public PXAction<ShippingZone> AddState;
		[PXButton(CommitChanges = true), PXUIField(DisplayName = Messages.Add,
				MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
		public virtual IEnumerable addState(PXAdapter adapter)
		{
			ShippingZone summary = ShippingZones.Current;

			if (summary == null)
				return adapter.Get();

			List<ShippingZoneLine> existingZoneLines = ShippingZoneLines.Select()
																.RowCast<ShippingZoneLine>()
																.ToList();

			foreach (State state in CountryStatesList.Cache.Updated)
			{
				if (state.Selected != true ||
					(existingZoneLines != null && existingZoneLines.Any(x => x.CountryID == state.CountryID && x.StateID == state.StateID)))
				{
					continue;
				}

				var setupLine = new ShippingZoneLine
				{
					ZoneID = summary?.ZoneID,
					CountryID = state.CountryID,
					StateID = state.StateID
				};

				ShippingZoneLines.Insert(setupLine);
			}

			return adapter.Get();
		}
		#endregion

		#region Events
		public void _(Events.RowSelected<ShippingZone> e)
		{
			if (!(e.Row is ShippingZone row))
				return;

			AddCountryStates.SetEnabled(!string.IsNullOrEmpty(row.ZoneID));
			CountryStatesList.AllowInsert = false;
			CountryStatesList.AllowDelete = false;
		}

		public void _(Events.RowInserting<ShippingZone> e)
		{
			if (e.Row == null)
				return;

			ShippingZone zone = PXSelect<ShippingZone,
									Where<ShippingZone.zoneID, Equal<Required<ShippingZone.zoneID>>>>
										.SelectWindowed(this, 0, 1, (e.Row).ZoneID);

			if (zone != null)
			{
				e.Cache.RaiseExceptionHandling<ShippingZone.zoneID>(e.Row, e.Row.ZoneID, new PXException(ErrorMessages.RecordExists));
				e.Cancel = true;
			}
		}

		public void _(Events.RowPersisting<ShippingZoneLine> e)
		{
			if (e.Operation.Command() == PXDBOperation.Delete)
				return;

			ShippingZoneLine similarLine = SelectFrom<ShippingZoneLine>
					.Where<ShippingZoneLine.countryID.IsEqual<ShippingZoneLine.countryID.FromCurrent>
						.And<ShippingZoneLine.stateID.IsNull.Or<ShippingZoneLine.stateID.FromCurrent.IsNull>
							.Or<ShippingZoneLine.stateID.IsEqual<ShippingZoneLine.stateID.FromCurrent>>>
						.And<ShippingZoneLine.zoneID.IsNotEqual<ShippingZoneLine.zoneID.FromCurrent>
							.Or<ShippingZoneLine.lineNbr.IsNotEqual<ShippingZoneLine.lineNbr.FromCurrent>>>>
					.View.SelectSingleBound(this, new[] { e.Row });

			if (similarLine == null)
				return;

			if (e.Row.StateID == null && similarLine.StateID != null)
			{
				if (e.Cache.RaiseExceptionHandling<ShippingZoneLine.stateID>(e.Row, e.Row.StateID,
						new PXSetPropertyException(e.Row, Messages.AlreadyCountryAddedWithState, PXErrorLevel.RowError, similarLine.ZoneID)))
					throw new PXRowPersistingException(nameof(ShippingZoneLine), e.Row, Messages.AlreadyCountryAddedWithState, similarLine.ZoneID);
			}
			else if (e.Row.StateID != null && similarLine.StateID == null)
			{
				if (e.Cache.RaiseExceptionHandling<ShippingZoneLine.stateID>(e.Row, e.Row.StateID,
						new PXSetPropertyException(e.Row, Messages.AlreadyCountryConfiguredWithoutState, PXErrorLevel.RowError, similarLine.ZoneID)))
					throw new PXRowPersistingException(nameof(ShippingZoneLine), e.Row, Messages.AlreadyCountryConfiguredWithoutState, similarLine.ZoneID);
			}
			else
			{
				if (e.Cache.RaiseExceptionHandling<ShippingZoneLine.countryID>(e.Row, e.Row.CountryID,
						new PXSetPropertyException(e.Row, Messages.CountryAndStateCannotBeDuplicated, PXErrorLevel.RowError, similarLine.ZoneID)))
					throw new PXRowPersistingException(nameof(ShippingZoneLine), e.Row, Messages.CountryAndStateCannotBeDuplicated, similarLine.ZoneID);
			}
		}

		public void _(Events.RowDeleting<ShippingZone> e)
		{
			if (e.Row == null)
				return;

			var activePlans = PXSelect<SOOrchestrationPlan,
									Where<SOOrchestrationPlan.shippingZoneID, Equal<Required<ShippingZone.zoneID>>,
													And<SOOrchestrationPlan.isActive, Equal<True>>>>
																			.Select(this, e.Row.ZoneID)
																			.RowCast<SOOrchestrationPlan>()
																			.ToList();

			if (activePlans != null)
			{
				var planIdEnumerable = activePlans.Select(p => p.PlanID);
				string planIDs = string.Join(", ", planIdEnumerable);

				if (planIDs != string.Empty)
					throw new PXSetPropertyException(e.Row, Messages.ShippingZoneInOrchestrationPlan, PXErrorLevel.Error, e.Row.ZoneID, planIDs);
			}
		}
		#endregion
	}
}
