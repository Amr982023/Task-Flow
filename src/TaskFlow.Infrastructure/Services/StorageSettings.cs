namespace TaskFlow.Infrastructure.Services;

public class StorageSettings
{
    public const string SectionName = "Storage";

    /// <summary>Folder where attachments are saved (relative paths start from the application folder).</summary>
    public string LocalPath { get; set; } = "App_Data/uploads";
}
