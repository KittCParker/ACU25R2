using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.PM;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.EP.ClockInClockOut
{
	[PXInternalUseOnly]
	public abstract class ClockInClockOutBase<TGraph, TEntity> : PXGraphExtension<TGraph>, IClockInClockOut
		where TGraph : PXGraph
		where TEntity : class, IBqlTable, new()
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.clockInClockOut>();

		protected virtual void _(Events.RowPersisted<TEntity> e)
		{
			if (e.Operation == PXDBOperation.Delete && e.TranStatus == PXTranStatus.Open)
			{
				Guid? noteID = e.Cache.GetValue(e.Row, NoteIdField) as Guid?;
				if (noteID != null)
				{
					PXUpdate<Set<EPTimeLog.relatedEntityID, Null>, EPTimeLog,
						Where<EPTimeLog.relatedEntityID, Equal<Required<EPTimeLog.relatedEntityID>>>>.Update(Base, noteID);
				}
			}
		}

		#region IClockInClockOut implementation

		public virtual TimeLogData GetTimeLogData(Guid? noteID)
		{
			TimeLogData data = new TimeLogData()
			{
				ProjectID = ProjectDefaultAttribute.NonProject(),
				TaskID = null,
				DocumentNbr = null,
				Summary = null
			};

			return data;
		}

		public virtual Type DbTable => Base.PrimaryItemType;
		public virtual string NoteIdField => EntityHelper.GetNoteField(DbTable);

		public virtual Guid? SelectEntityID(Dictionary<string, string> fields)
		{
			Guid? noteID = null;

			HashSet<string> cacheKeys = Base.GetPrimaryCache().Keys.ToHashSet();
			List<PXDataField> dataFields = new List<PXDataField> { new PXDataField(NoteIdField) };

			foreach (var field in fields)
			{
				if (cacheKeys.Contains(field.Key))
				{
					string value = field.Value.TrimEnd().TrimEnd('+');
					dataFields.Add(new PXDataField(field.Key));
					dataFields.Add(new PXDataFieldValue(field.Key, value));
				}
			}

			using (PXDataRecord record = PXDatabase.SelectSingle(DbTable, dataFields.ToArray()))
			{
				noteID = record?.GetGuid(0);
			}

			return noteID;
		}

		#endregion
	}
}
