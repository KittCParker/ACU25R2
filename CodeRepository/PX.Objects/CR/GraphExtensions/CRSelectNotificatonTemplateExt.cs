using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.EP;
using PX.SM;
using static PX.Objects.CR.Extensions.NotificationFilter.insertTemplateText;

namespace PX.Objects.CR.Extensions
{
	#region DACs

	[Serializable]
	[PXHidden]
	public class NotificationFilter : PXBqlTable, IBqlTable
	{
		#region NotificationName

		public abstract class notificationName : PX.Data.BQL.BqlString.Field<notificationName> { }

		[PXSelector(typeof(Search2<Notification.name,
					LeftJoin<SiteMap, On<SiteMap.screenID, Equal<Notification.screenID>>,
					LeftJoin<EPActivityType, On<EPActivityType.type, Equal<Notification.type>>>>,
				Where<EPActivityType.application, NotEqual<PXActivityApplicationAttribute.system>>>),
			fieldList: new []
			{
				typeof(Notification.name),
				typeof(SiteMap.title),
				typeof(Notification.screenID),
				typeof(Notification.subject)
			},
			Headers = new string[] { "Description", "Screen Name", "Screen ID", "Subject" },
			DescriptionField = typeof(Notification.name))]
		[PXString(255, InputMask = "", IsUnicode = true)]
		[PXUIField(DisplayName = "Template")]
		[PXDefault()]
		public virtual string NotificationName { get; set; }

		#endregion

		#region InsertTemplateText

		public abstract class insertTemplateText : PX.Data.BQL.BqlInt.Field<insertTemplateText>
		{
			public const int ReplacingEmailBody = 0;
			public class replacingEmailBody : BqlInt.Constant<replacingEmailBody>
			{
				public replacingEmailBody() : base(ReplacingEmailBody) { }
			}
			public const int AfterEmailBody = 1;
			public class afterEmailBody : BqlInt.Constant<afterEmailBody>
			{
				public afterEmailBody() : base(AfterEmailBody) { }
			}
			public const int BeforeEmailBody = 2;
			public class beforeEmailBody : BqlInt.Constant<beforeEmailBody>
			{
				public beforeEmailBody() : base(BeforeEmailBody) { }
			}
		}
		[PXInt]
		[PXDefault(BeforeEmailBody)]
		[PXIntList(
				new[] { ReplacingEmailBody, AfterEmailBody, BeforeEmailBody },
				new[] { Messages.ReplacingEmailBody, Messages.AfterEmailBody, Messages.BeforeEmailBody })]
		[PXUIField(DisplayName = "Insert Template Text")]
		public virtual int? InsertTemplateText { get; set; }

		#endregion
	}

	#endregion

	/// <exclude/>
	public abstract class CRSelectNotificatonTemplateExt<TGraph, TMaster>
		: PXGraphExtension<TGraph>
			where TGraph : PXGraph
			where TMaster : class, IBqlTable, new()
	{
		#region Views

		[PXViewName(Messages.NotificationTemplate)]
		public CRValidationFilter<NotificationFilter> NotificationInfo;

		#endregion

		#region Actions

		public PXAction<TMaster> LoadEmailSource;
		[PXUIField(DisplayName = "Select Template", MapViewRights = PXCacheRights.Select, MapEnableRights = PXCacheRights.Update)]
		[PXButton(Tooltip = Messages.SelectTemplateTooltip)]
		protected virtual IEnumerable loadEmailSource(PXAdapter adapter)
		{
			if (NotificationInfo.AskExtFullyValid(DialogAnswerType.Positive))
			{
				Notification notification = PXSelect<Notification, Where<Notification.name, Equal<Required<Notification.name>>>>
					.Select(Base, NotificationInfo.Current.NotificationName);

				var _attachments = new List<Guid>();
				foreach (NoteDoc noteDoc in PXSelect<NoteDoc, Where<NoteDoc.noteID, Equal<Required<NoteDoc.noteID>>>>.Select(Base, notification.NoteID))
				{
					_attachments.Add((Guid)noteDoc.FileID);
				}

				PXNoteAttribute.SetFileNotes(Base.Caches<TMaster>(), Base.Caches<TMaster>().Current, _attachments.ToArray());

				MapData(notification);
			}

			if (Base.IsContractBasedAPI)
				Base.Actions.PressSave();

			return adapter.Get();
		}

		#endregion

		#region Methods

		public abstract void MapData(Notification notification);

		#endregion
	}
}
