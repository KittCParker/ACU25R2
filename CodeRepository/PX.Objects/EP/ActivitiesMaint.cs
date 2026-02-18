using System;
using PX.Data;
using PX.Objects.CR.Extensions;

namespace PX.Objects.EP
{
	[Serializable]
	[PXHidden]
	public partial class ActivitySource : PXBqlTable, IBqlTable, INotable
	{
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXGuid]
		[PXNote]
		public Guid? NoteID { get; set; }
	}

	[Obsolete]
	public class ActivitiesMaint : PXGraph<ActivitiesMaint>
	{
		#region Extensions

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class ActivitiesMaint_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<ActivitiesMaint_ActivityDetailsExt, ActivitiesMaint, ActivitySource, ActivitySource.noteID> { }

		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class ActivitiesMaint_ActivityDetailsExt : ActivityDetailsExt<ActivitiesMaint, ActivitySource, ActivitySource.noteID> { }

		#endregion

		[PXHidden] 
		public PXFilter<ActivitySource>
			Filter;

		public ActivitiesMaint()
		{
		}
	}
}
