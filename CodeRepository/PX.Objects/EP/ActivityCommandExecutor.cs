using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using PX.Data.EP;

namespace PX.Objects.EP
{
	public class ActivityCommandExecutor: IActivityCommandExecutor
	{
		private readonly Dictionary<string, Action<string, object>> _commandHandlers = new(StringComparer.OrdinalIgnoreCase);

		public ActivityCommandExecutor(IActivityService activityService)
		{
			RegisterActivityExecuteHandlers(activityService);
		}

		public void Execute(string commandName, string commandArgs, [CanBeNull] object refNoteId)
		{
			if (_commandHandlers.TryGetValue(commandName, out var handler))
				handler(commandArgs, refNoteId);
		}

		private void RegisterActivityExecuteHandlers(IActivityService activityService)
		{
			_commandHandlers.Add(ActivityCommands.Refresh, (_, _) => { });
			_commandHandlers.Add(ActivityCommands.OpenItem, (commandArgs, _) => activityService.Open(commandArgs));
			_commandHandlers.Add(ActivityCommands.Complete, (commandArgs, _) => activityService.Complete(commandArgs));
			_commandHandlers.Add(ActivityCommands.Cancel, (commandArgs, _) => activityService.Cancel(commandArgs));
			_commandHandlers.Add(ActivityCommands.NewTask, (_, refNoteId) =>
			{
				if (refNoteId != null) activityService.CreateTask(refNoteId);
			});
			_commandHandlers.Add(ActivityCommands.NewEvent, (_, refNoteId) =>
			{
				if (refNoteId != null) activityService.CreateEvent(refNoteId);
			});
			_commandHandlers.Add(ActivityCommands.NewEmail, (_, refNoteId) =>
			{
				if (refNoteId != null) activityService.CreateEmailActivity(refNoteId, 0 /* use default */);
			});
			_commandHandlers.Add(ActivityCommands.NewActivity,
				(commandArgs, refNoteId) => activityService.CreateActivity(refNoteId, commandArgs));
			_commandHandlers.Add(ActivityCommands.ShowAll, (_, refNoteId) =>
			{
				if (refNoteId != null) activityService.ShowAll(refNoteId);
			});
			_commandHandlers.Add(ActivityCommands.Dismiss, (commandArgs, _) => activityService.Dismiss(commandArgs));
			_commandHandlers.Add(ActivityCommands.Snooze, (commandArgs, _) =>
			{
				var separatorIndex = commandArgs.IndexOf('|');
				if (separatorIndex > -1)
				{
					var keys = commandArgs.Substring(0, separatorIndex);
					var minutes = commandArgs.Length == separatorIndex - 1
						? "0"
						: commandArgs.Substring(separatorIndex + 1);
					activityService.Defer(keys, int.Parse(minutes));
				}
			});
		}
	}
}
