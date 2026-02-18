using PX.Data;
using PX.Objects.EP;
using PX.SM;
using System;

namespace PX.Objects.CR
{
	/// <summary>
	/// Cache extension for add selector and adjust behavior of <see cref="Notification.Type"/> field.
	/// </summary>
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	[Serializable]
	public sealed class NotificationActivityTypeExt : PXCacheExtension<Notification>
	{
		#region Type
		/// <summary>
		/// The type of the activity.
		/// </summary>
		/// <value>
		/// Corresponds to the value of the <see cref="EPActivityType.Type"/> field.
		/// </value>
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXSelector(typeof(Search<EPActivityType.type,
			Where<EPActivityType.classID, Equal<CRActivityClass.email>>>),
			typeof(EPActivityType.type),
			typeof(EPActivityType.description),
			typeof(EPActivityType.active),
			DescriptionField = typeof(EPActivityType.description))]
		[PXRestrictor(typeof(Where<EPActivityType.active, Equal<True>>), Messages.InactiveActivityType, typeof(EPActivityType.type))]
		[PXDefault(typeof(EPActivityType.type.email))]
		public string Type { get; set; }
		#endregion
	}
}
