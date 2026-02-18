using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.Common.GraphExtensions;

namespace PX.Objects.AM.GraphExtensions
{
	public class BomOperCurySettingsBOMMaint : BomOperCurySettingsBomExtensionBase<BOMMaint> { public static bool IsActive() => true; }
	public class BomOperCurySettingsEngineeringWorkbenchMaint : BomOperCurySettingsBomExtensionBase<EngineeringWorkbenchMaint> { public static bool IsActive() => true; }

	/// <summary>
	/// Shared changes for extensions which use BOMBaseGraph
	/// </summary>
	public abstract class BomOperCurySettingsBomExtensionBase<TGraph> : BomOperCurySettingsBase<TGraph>
		where TGraph : BOMBaseGraph<TGraph>, new()
	{
		/// Overrides <seealso cref="BOMBaseGraph{TGraph}.EnableOperCache(bool)"/>
		[PXOverride] // TODO: use full overriding (include base method)
		public virtual void EnableOperCache(bool enabled)
		{ // TODO: consider making this method non-virtual (do you actually expect C# overriding of it?)
			var view = Base.Views[this.ViewName];
			if(view != null)
			{
				view.AllowInsert = enabled;
				view.AllowUpdate = enabled;
				view.AllowDelete = enabled;
			}
		}
	}

	public abstract class BomOperCurySettingsBase<TGraph> : CurySettingsExtension<TGraph, AMBomOper, AMBomOperCury>
		where TGraph : PXGraph
	{
		protected override List<Type> ComposeCommand()
		{
			List<Type> list = new List<Type>(15)
				{
					typeof(Select<,>),
					typeof(AMBomOperCury),
					typeof(Where<,,>),
					typeof(AMBomOperCury.bOMID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomOper.bOMID),
					typeof(And<,,>),
					typeof(AMBomOperCury.revisionID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomOper.revisionID),
					typeof(And<,,>),
					typeof(AMBomOperCury.operationID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomOper.operationID),
					typeof(And<,>),
					typeof(AMBomOperCury.curyID),
					typeof(Equal<>),
					typeof(Optional<>),
					typeof(AccessInfo.baseCuryID)
				};

			return list;
		}
	}
}
