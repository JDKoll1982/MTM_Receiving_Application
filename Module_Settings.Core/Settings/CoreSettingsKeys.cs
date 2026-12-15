namespace MTM_Receiving_Application.Module_Settings.Core.Settings;

public static class CoreSettingsKeys
{
    public const string SystemCategory = "System";
    public const string UserCategory = "User";

    public static class Session
    {
        public const string InactivityTimeoutMinutes = "Core.Session.InactivityTimeoutMinutes";
    }

    public static class Search
    {
        public const string TokenDelimiter = "Core.Search.TokenDelimiter";
    }

    public static class LabelView
    {
        public const string ExecutablePath = "Core.LabelView.ExecutablePath";
        public const string MainWindowButtons = "Core.LabelView.MainWindowButtons";
        public const string MainWindowButtonRows = "Core.LabelView.MainWindowButtonRows";
        public const string ExecutableFileName = "LV.exe";
        public const string DefaultExecutablePath =
            @"C:\Program Files (x86)\Teklynx\LABELVIEW 2022\LV.exe";
    }
}
