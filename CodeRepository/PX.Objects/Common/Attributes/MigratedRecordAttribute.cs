using System;
using System.Collections;
using System.Reflection;
using PX.Data;

namespace PX.Objects.Common.MigrationMode
{
	/// <summary>
	/// Attribute that sets <c>true</c> on the underlying field defaulting 
	/// if migration mode is activated in the specified setup field, and
	/// <c>false</c> otherwise.
	/// </summary>
	[PXDBBool]
	[PXDefault]
	public class MigratedRecordAttribute : PXAggregateAttribute, IPXFieldDefaultingSubscriber
	{
		public virtual Type MigrationModeSetupField
		{
			get;
			private set;
		}
		

		
		public MigratedRecordAttribute(Type migrationModeSetupField)
			: base()
		{
			MigrationModeSetupField = migrationModeSetupField;
		}
		
		public virtual void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			Type Tsetup = BqlCommand.Compose(typeof(PXSetup<>), MigrationModeSetupField.DeclaringType);
			MethodInfo select = Tsetup.GetMethod("Select", BindingFlags.Public | BindingFlags.Static);
			var source = (IList)select.Invoke(null, new object[] { sender.Graph, new object[] { } });
			bool? _isMigrationModeEnabled = 
				source != null && 
				source.Count > 0 && 
				(sender.Graph.Caches[MigrationModeSetupField.DeclaringType].GetValue(
				PXResult.Unwrap(source[0], MigrationModeSetupField.DeclaringType)
					, MigrationModeSetupField.Name) as bool?) == true;
			e.NewValue = _isMigrationModeEnabled;
		}
	}
}
