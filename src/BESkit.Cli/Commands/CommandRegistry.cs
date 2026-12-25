static class CommandRegistry {
 public static List<ICommand> Create(){
    var commands = new List<ICommand>();
    commands.AddRange(FilesBasicCommands.Create());
    commands.AddRange(SearchBasicCommands.Create());
    commands.AddRange(DevelopmentBasicCommands.Create());
    commands.AddRange(GitBasicCommands.Create());
    commands.AddRange(ArchivesBasicCommands.Create());
    commands.AddRange(SystemBasicCommands.Create());
    commands.AddRange(FilesAdditionalCommands.Create());
    commands.AddRange(SearchAdditionalCommands.Create());
    commands.AddRange(DevelopmentAdditionalCommands.Create());
    commands.AddRange(GitAdditionalCommands.Create());
    commands.AddRange(RevitAdditionalCommands.Create());
    commands.AddRange(NetworkAdditionalCommands.Create());
    commands.AddRange(ArchivesAdditionalCommands.Create());
    commands.AddRange(Recovery.Create());
    commands.AddRange(ConversionIntegrationCommands.Create());
    commands.AddRange(MediaIntegrationCommands.Create());
    commands.AddRange(GitIntegrationCommands.Create());
    commands.AddRange(SystemIntegrationCommands.Create());
    commands.AddRange(NetworkIntegrationCommands.Create());
    commands.AddRange(RevitIntegrationCommands.Create());
    commands.AddRange(AutomationIntegrationCommands.Create());
    commands.AddRange(Settings.Create());
    commands.AddRange(ExtensionCommands.Create());
    commands.AddRange(BulkFileCommands.Create());
    commands.AddRange(FileOrganizationCommands.Create());
    commands.AddRange(FileInspectionAndArchiveCommands.Create());
    commands.AddRange(FolderSynchronizationCommands.Create());
    commands.AddRange(ManagedCopyCommands.Create());
    commands.AddRange(RecoverableSyncCommands.Create());
    commands.AddRange(FileMetadataCommands.Create());
    commands.AddRange(Shortcuts.Create());
    commands.AddRange(TerminalUi.Create());
    return commands;
 }
}
