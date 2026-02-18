using System;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CN.Common.DAC;
using PX.Objects.CR.Extensions;

namespace PX.Objects.PJ.ProjectManagement.PJ.Graphs
{
	public abstract class ProjectManagementActivityDetailsExt<TGraph, TPrimaryEntity, TPrimaryEntity_NoteID> : ActivityDetailsExt<TGraph, TPrimaryEntity, TPrimaryEntity_NoteID>
		where TGraph : PXGraph, new ()
		where TPrimaryEntity : BaseCache, IBqlTable, INotable, new ()
		where TPrimaryEntity_NoteID : IBqlField, IImplement<IBqlCastableTo<IBqlGuid>>
	{
		public Guid? CurrentProjectManagementEntityNoteId
		{
			get;
			set;
		}

		public override Guid? GetRefNoteID()
		{
			if (Base.IsMobile)
			{
				return CurrentProjectManagementEntityNoteId;
			}
			else
			{
				return base.GetRefNoteID();
			}
		}

		public virtual void _(Events.RowSelected<TPrimaryEntity> args)
		{
			this.CurrentProjectManagementEntityNoteId = this.CurrentProjectManagementEntityNoteId ?? (Base.Caches[typeof(TPrimaryEntity)].Current as BaseCache)?.NoteID;
		}

		protected void SetActivityDefaultSubject(string subjectPattern, params object[] subjectFields)
		{
			this.DefaultSubject = PXMessages.LocalizeFormatNoPrefixNLA(subjectPattern, subjectFields);
		}
	}
}
