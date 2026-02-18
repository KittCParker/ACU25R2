using System;
using PX.Common;
using PX.Data;
using PX.Objects.EP;
using Serilog;
using PX.Objects.Common;
using System.Linq;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.CR.Extensions
{
	/// <summary>
	/// The graph extension that inserts the initial activity on entity insertion.
	/// </summary>
	/// <typeparam name="TGraph">The base graph</typeparam>
	/// <typeparam name="TPrimaryEntity">The type of the primary entity</typeparam>
	public abstract class InitialActivityExt<TGraph, TPrimaryEntity>
		: PXGraphExtension<TGraph>
		where TGraph : PXGraph, new()
		where TPrimaryEntity : class, IBqlTable, INotable, new()
	{

		public SelectFrom<CRActivity>
			.Where<CRActivity.refNoteID.IsEqual<@P.AsGuid>>
			.View
			RelatedActivities;

		/// <exclude/>
		public bool SkipInitialActivityCreation { get; set; } = false;

		/// <exclude/>
		[InjectDependency]
		public ILogger Logger { get; protected set; }


		/// <exclude/>
		public virtual bool ShouldAddInitialActivity()
		{
			var cache = Base.Caches[typeof(TPrimaryEntity)];
			if (!SkipInitialActivityCreation
				&& cache.GetStatus(cache.Current) == PXEntryStatus.Inserted
				&& Base.Caches<TPrimaryEntity>().Rows.Current?.NoteID is { } noteId
				&& RelatedActivities.Select(noteId).Count == 0)
			{
				return true;
			}
			return false;
		}

		/// <exclude/>
		public virtual bool TryToPersistInitialActivity()
		{
			CRActivity activity = null;
			try
			{
				var cache = Base.Caches<CRActivity>();
				activity = NewInitialActivity();

				cache.AdjustReadonly<PXRestrictorAttribute>(activity).For<CRActivity.type>(r => r.SuppressVerify = true);
				cache.AdjustReadonly<ActivityEntityIDSelectorAttribute>(activity).For<CRActivity.refNoteID>(a => a.SuppressFillingContactAndBAccount = true);
				
				activity = cache.Insert(activity);
				if (cache.PersistInserted(activity))
				{
					cache.Remove(activity);
					Logger.Verbose("Initial activity persisted successfully {@Activity}", activity);
					return true;
				}

				Logger.Error("Failed to persist initial activity {@Activity}", activity);
				return false;
			}
			catch (Exception ex)
			{
				Logger.Error(ex, "Failed to persist initial activity {@Activity}", activity);
				return false;
			}
		}

		// false if error or if there is not statistics
		/// <exclude/>
		public virtual bool TryToPersistActivityStatistics()
		{
			CRActivityStatistics stats = null;
			try
			{
				var cache = Base.Caches<CRActivityStatistics>();
				
				stats = cache.Rows.Inserted.FirstOrDefault();
				if (stats is null)
				{
					Logger.Verbose("No activity statistics to persist");
					return false;
				}

				if (cache.PersistInserted(stats))
				{
					cache.Remove(stats);
					Logger.Verbose("Activity statistics persisted successfully {@ActivityStatistics}", stats);
					return true;
				}

				Logger.Error("Failed to persist activity statistics {@ActivityStatistics}", stats);
				return false;
			}
			catch (Exception ex)
			{
				Logger.Error(ex, "Failed to persist activity statistics {@ActivityStatistics}", stats);
				return false;
			}
		}

		/// <exclude/>
		public virtual CRActivity NewInitialActivity()
		{
			return new()
			{
				Subject       = GetInitialActivitySubject(),
				Type          = EPActivityType.type.SystemMessage,
				StartDate     = PXTimeZoneInfo.Now,
				UIStatus      = ActivityStatusListAttribute.Completed,
				RefNoteIDType = typeof(CRCase).FullName,
				RefNoteID     = Base.Caches<TPrimaryEntity>().Rows.Current?.NoteID
				             ?? throw new PXInvalidOperationException(MessagesNoPrefix.CannotCreateInitialActivityRefNoteIdIsNull),
			};
		}

		/// <exclude/>
		public virtual string GetInitialActivityType() => EPActivityType.type.SystemMessage;

		/// <exclude/>
		public virtual string GetInitialActivitySubject() => PXMessages.LocalizeNoPrefix(FieldValues.CaseCreatedInERP);

		/// <exclude/>
		public virtual void FillInitialActivity(CRActivity activity)
		{
			activity.ContactID      = null;
			activity.BAccountID     = null;
			activity.DocumentNoteID = null;
		}

		/// Overrides <seealso cref="PXGraph.PreCommit"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual void PreCommit()
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			if (ShouldAddInitialActivity())
			{
				if (TryToPersistInitialActivity())
					TryToPersistActivityStatistics();
			}
		}

		#region Events

		protected virtual void _(Events.RowInserting<CRActivity> e, PXRowInserting del)
		{
			// to trigger ActivitiesExt events first
			del?.Invoke(e.Cache, e.Args);
			if (e.Row?.Type !=  GetInitialActivityType())
				return;

			FillInitialActivity(e.Row);
		}

		#endregion
	}
}
