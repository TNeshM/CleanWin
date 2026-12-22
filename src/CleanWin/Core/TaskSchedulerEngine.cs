using System;
using System.IO;
using System.Runtime.InteropServices;

namespace CleanWin.Core;

public sealed record TaskState(bool Exists, bool IsEnabled, string? Error);

public static class TaskSchedulerEngine
{
    public static TaskState QueryTask(string folderPath, string taskName)
    {
        try
        {
            var comType = Type.GetTypeFromProgID("Schedule.Service");
            if (comType is null)
                return new TaskState(false, false, "Schedule.Service unavailable");

            dynamic service = Activator.CreateInstance(comType)!;
            service.Connect();
            dynamic folder = service.GetFolder(folderPath);
            dynamic task = folder.GetTask(taskName);
            bool enabled = (bool)task.Enabled;
            return new TaskState(true, enabled, null);
        }
        catch (FileNotFoundException)
        {
            return new TaskState(false, false, null);
        }
        catch (DirectoryNotFoundException)
        {
            return new TaskState(false, false, null);
        }
        catch (COMException ex) when (ex.HResult == unchecked((int)0x80070002) || ex.HResult == unchecked((int)0x80070003))
        {
            return new TaskState(false, false, null);
        }
        catch (UnauthorizedAccessException ex)
        {
            return new TaskState(true, false, ex.Message);
        }
        catch (Exception ex)
        {
            return new TaskState(false, false, ex.Message);
        }
    }

    public static void SetTaskEnabled(string folderPath, string taskName, bool enabled)
    {
        try
        {
            var comType = Type.GetTypeFromProgID("Schedule.Service")
                ?? throw new InvalidOperationException("Планировщик заданий COM недоступен.");

            dynamic service = Activator.CreateInstance(comType)!;
            service.Connect();
            dynamic folder = service.GetFolder(folderPath);
            dynamic task = folder.GetTask(taskName);
            task.Enabled = enabled;
        }
        catch (FileNotFoundException)
        {
            // Task does not exist on this OS edition
        }
        catch (DirectoryNotFoundException)
        {
            // Folder does not exist on this OS edition
        }
        catch (COMException ex) when (ex.HResult == unchecked((int)0x80070002) || ex.HResult == unchecked((int)0x80070003))
        {
            // Task or folder not found
        }
    }
}
