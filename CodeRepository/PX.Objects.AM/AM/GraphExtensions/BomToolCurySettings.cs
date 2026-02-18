using System;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.Common.GraphExtensions;

namespace PX.Objects.AM.GraphExtensions
{
	public class BomToolCurySettingsBOMMaint : BomToolCurySettingsBase<BOMMaint> { public static bool IsActive() => true; }
	public class BomToolCurySettingsEngineeringWorkbenchMaint : BomToolCurySettingsBase<EngineeringWorkbenchMaint> { public static bool IsActive() => true; }

	public abstract class BomToolCurySettingsBase<TGraph> : CurySettingsExtension<TGraph, AMBomTool, AMBomToolCury>
		where TGraph : PXGraph
	{
		protected override List<Type> ComposeCommand()
		{
			List<Type> list = new List<Type>(15)
				{
					typeof(Select<,>),
					typeof(AMBomToolCury),
					typeof(Where<,,>),
					typeof(AMBomToolCury.bOMID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomTool.bOMID),
					typeof(And<,,>),
					typeof(AMBomToolCury.revisionID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomTool.revisionID),
					typeof(And<,,>),
					typeof(AMBomToolCury.operationID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomTool.operationID),
					typeof(And<,,>),
					typeof(AMBomToolCury.lineID),
					typeof(Equal<>),
					typeof(Current<>),
					typeof(AMBomTool.lineID),
					typeof(And<,>),
					typeof(AMBomToolCury.curyID),
					typeof(Equal<>),
					typeof(Optional<>),
					typeof(AccessInfo.baseCuryID)
				};

			return list;
		}
	}
}
