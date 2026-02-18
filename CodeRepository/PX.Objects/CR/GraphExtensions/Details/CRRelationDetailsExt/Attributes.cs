using System;
using System.Web.Compilation;
using PX.Data;
using PX.Objects.CR.Extensions.Cache;

namespace PX.Objects.CR
{
	/// <exclude/>
	public class StatusFieldAttribute : PXEventSubscriberAttribute, IPXFieldSelectingSubscriber
	{
		protected readonly Type _entityTypeField;

		protected string _entityTypeFieldName { get; set; }

		public StatusFieldAttribute(Type entityTypeField)
		{
			_entityTypeField = entityTypeField;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			_entityTypeFieldName = sender.GetField(_entityTypeField);
		}

		public void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			if (e.Row == null)
				return;

			var entityTypeName = sender.GetValue(e.Row, _entityTypeFieldName) as string;

			if (entityTypeName == null)
				return;

			var entityTypeCache = sender.Graph.Caches[GetRelatedEntityType(entityTypeName)];

			var field = entityTypeCache.GetField_WithAttribute<CRRelationDetail>();

			if (field.FieldName == null)
				return;

			if (field.Attribute.StatusFieldName == null)
				return;

			var stateOfTargetRecord = sender.Graph.Caches[GetRelatedEntityType(entityTypeName)].GetStateExt(null, field.Attribute.StatusFieldName);

			e.ReturnState = stateOfTargetRecord;

			if (e.ReturnState is PXFieldState state)
			{
				state.Enabled = false;
			}

			e.ReturnValue = sender.GetValue(e.Row, this._FieldName);
		}

		protected Type GetRelatedEntityType(string typeName) => PXBuildManager.GetType(typeName, false);
	}

	/// <exclude/>
	public class CRRelationDetail : PXEventSubscriberAttribute
	{
		protected readonly Type StatusField;
		protected readonly Type DescriptionField;
		protected readonly Type OwnerField;
		protected readonly Type DocumentDateField;

		public string StatusFieldName;
		public string DescriptionFieldName;
		public string OwnerFieldName;
		public string DocumentDateFieldName;

		public bool UseRecordId { get; }

		public CRRelationDetail(Type statusField, Type descriptionField, Type ownerField, Type documentDateField, bool useRecordId = true)
		{
			StatusField = statusField;
			DescriptionField = descriptionField;
			OwnerField = ownerField;
			DocumentDateField = documentDateField;
			UseRecordId = useRecordId;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			if (StatusField != null)
				StatusFieldName = sender.GetField(StatusField);

			if (DescriptionField != null)
				DescriptionFieldName = sender.GetField(DescriptionField);

			if (OwnerField != null)
				OwnerFieldName = sender.GetField(OwnerField);

			if (DocumentDateField != null)
				DocumentDateFieldName = sender.GetField(DocumentDateField);
		}

		public (string, string, int?, DateTime?) GetValues(PXCache cache, object entity)
		{
			(string, string, int?, DateTime?) result = (null, null, null, null);

			if (this.StatusFieldName != null)
				result.Item1 = cache.GetValue(entity, this.StatusFieldName) as string;

			if (this.DescriptionFieldName != null)
				result.Item2 = cache.GetValue(entity, this.DescriptionFieldName) as string;

			if (this.OwnerFieldName != null)
				result.Item3 = cache.GetValue(entity, this.OwnerFieldName) as int?;

			if (this.DocumentDateFieldName != null)
				result.Item4 = cache.GetValue(entity, this.DocumentDateFieldName) as DateTime?;

			return result;
		}
	}
}
