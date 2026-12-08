using AssetManagement.Application.AssetMovements.AssetMovementReports;
using AssetManagement.Application.Assets.SynchronizeMdmDevices;
using AssetManagement.Application.Inventories;
using AssetManagement.Application.Stores.AssetDiscrepancyReport;
using AssetManagement.Application.Users.SynchronizeEntraUsers;

namespace AssetManagement.Application.Settings.Definitions;

/// <summary>
/// The allow-list of settings that can be edited from the application.
/// </summary>
/// <remarks>
/// Anything not listed here (connection strings, Entra ID and Microsoft Graph
/// credentials, the ServiceDesk API key, allowed hosts) can never be read
/// or written through the settings API, and is never loaded from the database.
/// </remarks>
public static class ApplicationSettingDefinitions
{
    private const string ScheduleGroup = "Ütemezés";
    private const string RecipientsGroup = "Címzettek és tartalom";
    private const string TestModeGroup = "Teszt mód";
    private const string GeneralGroup = "Általános";
    private const string SynchronizationGroup = "Szinkronizáció";

    private const string StorePlaceholderHint = "A {0} helyére az áruház száma kerül.";

    public static IReadOnlyList<SettingSectionDefinition> Sections { get; } =
    [
        DailyReport(
            StartOfDayAssetReportOptions.SectionName,
            typeof(StartOfDayAssetReportOptions),
            "Nyitó riport – nem leadott eszközök",
            "Áruházanként küldött lista az alkalmazottaknál lévő, vissza nem hozott eszközökről, nap eleji időpontban."),

        DailyReport(
            EndOfDayAssetReportOptions.SectionName,
            typeof(EndOfDayAssetReportOptions),
            "Záró riport – nem leadott eszközök",
            "Áruházanként küldött lista az alkalmazottaknál lévő, vissza nem hozott eszközökről, nap végi időpontban."),

        new SettingSectionDefinition(
            OverdueAssetReportOptions.SectionName,
            typeof(OverdueAssetReportOptions),
            SettingSectionKind.ScheduledEmail,
            "Napok óta nem leadott eszközök",
            "Központi lista azokról az eszközökről, amelyeket a megadott számú napja nem hoztak vissza.",
            enabledProperty: nameof(OverdueAssetReportOptions.Enabled),
            scheduleProperty: nameof(OverdueAssetReportOptions.CronExpression),
            timeZoneProperty: nameof(OverdueAssetReportOptions.TimeZoneId),
            testModeProperty: nameof(OverdueAssetReportOptions.TestMode),
            intervalProperty: null,
            [
                (nameof(OverdueAssetReportOptions.Enabled), "Engedélyezve", SettingValueType.Boolean, ScheduleGroup, null),
                (nameof(OverdueAssetReportOptions.CronExpression), "Ütemezés", SettingValueType.Schedule, ScheduleGroup, null),
                (nameof(OverdueAssetReportOptions.TimeZoneId), "Időzóna", SettingValueType.TimeZone, ScheduleGroup, null),
                (nameof(OverdueAssetReportOptions.MinimumUnreturnedDays), "Legalább ennyi napja nincs leadva", SettingValueType.Integer, RecipientsGroup, null),
                (nameof(OverdueAssetReportOptions.RecipientAddresses), "Címzettek", SettingValueType.EmailAddressList, RecipientsGroup, null),
                (nameof(OverdueAssetReportOptions.Subject), "Tárgy", SettingValueType.Text, RecipientsGroup, null),
                (nameof(OverdueAssetReportOptions.TestMode), "Teszt mód", SettingValueType.Boolean, TestModeGroup, "Bekapcsolva a riport csak a teszt címzettnek megy ki."),
                (nameof(OverdueAssetReportOptions.TestRecipientAddress), "Teszt címzett", SettingValueType.EmailAddress, TestModeGroup, null),
            ]),

        new SettingSectionDefinition(
            StoreAssetDiscrepancyReportOptions.SectionName,
            typeof(StoreAssetDiscrepancyReportOptions),
            SettingSectionKind.ScheduledEmail,
            "Heti eltérés riport",
            "Az áruházi célértékek és a tényleges eszközszám közötti eltérések heti összesítője.",
            enabledProperty: nameof(StoreAssetDiscrepancyReportOptions.Enabled),
            scheduleProperty: nameof(StoreAssetDiscrepancyReportOptions.CronExpression),
            timeZoneProperty: nameof(StoreAssetDiscrepancyReportOptions.TimeZoneId),
            testModeProperty: nameof(StoreAssetDiscrepancyReportOptions.TestMode),
            intervalProperty: null,
            [
                (nameof(StoreAssetDiscrepancyReportOptions.Enabled), "Engedélyezve", SettingValueType.Boolean, ScheduleGroup, null),
                (nameof(StoreAssetDiscrepancyReportOptions.CronExpression), "Ütemezés", SettingValueType.Schedule, ScheduleGroup, null),
                (nameof(StoreAssetDiscrepancyReportOptions.TimeZoneId), "Időzóna", SettingValueType.TimeZone, ScheduleGroup, null),
                (nameof(StoreAssetDiscrepancyReportOptions.RecipientAddresses), "Címzettek", SettingValueType.EmailAddressList, RecipientsGroup, null),
                (nameof(StoreAssetDiscrepancyReportOptions.Subject), "Tárgy", SettingValueType.Text, RecipientsGroup, null),
                (nameof(StoreAssetDiscrepancyReportOptions.ExcludedStoreNumbers), "Kihagyott áruházszámok", SettingValueType.TextList, RecipientsGroup, "Ezek az áruházak nem szerepelnek a riportban."),
                (nameof(StoreAssetDiscrepancyReportOptions.TestMode), "Teszt mód", SettingValueType.Boolean, TestModeGroup, "Bekapcsolva a riport csak a teszt címzettnek megy ki."),
                (nameof(StoreAssetDiscrepancyReportOptions.TestRecipientAddress), "Teszt címzett", SettingValueType.EmailAddress, TestModeGroup, null),
            ]),

        new SettingSectionDefinition(
            InventoryOptions.SectionName,
            typeof(InventoryOptions),
            SettingSectionKind.ScheduledEmail,
            "Leltár-értesítések és emlékeztető",
            "Leltárindításkor küldött értesítés és a határidő előtti napi emlékeztető.",
            enabledProperty: nameof(InventoryOptions.NotificationsEnabled),
            scheduleProperty: nameof(InventoryOptions.ReminderCronExpression),
            timeZoneProperty: nameof(InventoryOptions.TimeZoneId),
            testModeProperty: nameof(InventoryOptions.TestMode),
            intervalProperty: null,
            [
                (nameof(InventoryOptions.NotificationsEnabled), "Értesítések engedélyezve", SettingValueType.Boolean, ScheduleGroup, null),
                (nameof(InventoryOptions.ReminderCronExpression), "Emlékeztető ütemezése", SettingValueType.Schedule, ScheduleGroup, null),
                (nameof(InventoryOptions.TimeZoneId), "Időzóna", SettingValueType.TimeZone, ScheduleGroup, null),
                (nameof(InventoryOptions.ReminderDaysBeforeDueDate), "Emlékeztető a határidő előtt (nap)", SettingValueType.Integer, ScheduleGroup, null),
                (nameof(InventoryOptions.StoreRecipientAddressesTemplate), "Áruházi címzett sablonok", SettingValueType.EmailAddressList, RecipientsGroup, StorePlaceholderHint),
                (nameof(InventoryOptions.RecipientAddresses), "Központi címzettek", SettingValueType.EmailAddressList, RecipientsGroup, null),
                (nameof(InventoryOptions.ApplicationUrl), "Alkalmazás címe a levelekben", SettingValueType.Url, RecipientsGroup, "A levelekben szereplő link erre a címre mutat."),
                (nameof(InventoryOptions.TestMode), "Teszt mód", SettingValueType.Boolean, TestModeGroup, "Bekapcsolva minden értesítés csak a teszt címzettnek megy ki."),
                (nameof(InventoryOptions.TestRecipientAddress), "Teszt címzett", SettingValueType.EmailAddress, TestModeGroup, null),
            ]),

        new SettingSectionDefinition(
            SynchronizeEntraUsersOptions.SectionName,
            typeof(SynchronizeEntraUsersOptions),
            SettingSectionKind.UserSynchronization,
            "Felhasználó-szinkron",
            "A felhasználók és szerepköreik rendszeres szinkronizálása a Microsoft Entra ID-ból.",
            enabledProperty: nameof(SynchronizeEntraUsersOptions.Enabled),
            scheduleProperty: null,
            timeZoneProperty: null,
            testModeProperty: null,
            intervalProperty: nameof(SynchronizeEntraUsersOptions.Interval),
            [
                (nameof(SynchronizeEntraUsersOptions.Enabled), "Engedélyezve", SettingValueType.Boolean, GeneralGroup, null),
                (nameof(SynchronizeEntraUsersOptions.Interval), "Futási gyakoriság (perc)", SettingValueType.IntervalMinutes, GeneralGroup, "Legalább 1 perc."),
                (nameof(SynchronizeEntraUsersOptions.IncludeGuestUsers), "Vendégfelhasználók szinkronizálása", SettingValueType.Boolean, GeneralGroup, null),
            ]),

        new SettingSectionDefinition(
            SynchronizeMdmDevicesOptions.SectionName,
            typeof(SynchronizeMdmDevicesOptions),
            SettingSectionKind.MdmSynchronization,
            "Microsoft Intune",
            "Az eszközök operációs rendszerének és verziójának rendszeres szinkronizálása az Intune-ból. A kapcsolódási adatok (app regisztráció) a szerver konfigurációjában vannak.",
            enabledProperty: nameof(SynchronizeMdmDevicesOptions.Enabled),
            scheduleProperty: null,
            timeZoneProperty: null,
            testModeProperty: null,
            intervalProperty: nameof(SynchronizeMdmDevicesOptions.Interval),
            [
                (nameof(SynchronizeMdmDevicesOptions.Enabled), "Automatikus szinkron engedélyezve", SettingValueType.Boolean, SynchronizationGroup, null),
                (nameof(SynchronizeMdmDevicesOptions.Interval), "Futási gyakoriság (perc)", SettingValueType.IntervalMinutes, SynchronizationGroup, "1440 perc = naponta. Legalább 1 perc."),
            ]),
    ];

    private static readonly Dictionary<string, SettingSectionDefinition> SectionsByName =
        Sections.ToDictionary(section => section.Name, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<Type, SettingSectionDefinition> SectionsByType =
        Sections.ToDictionary(section => section.OptionsType);

    public static SettingSectionDefinition? FindSection(string name) =>
        SectionsByName.GetValueOrDefault(name);

    public static SettingSectionDefinition? FindSection(Type optionsType) =>
        SectionsByType.GetValueOrDefault(optionsType);

    /// <summary>
    /// Finds a setting by its full configuration key, for example <c>Mdm:Synchronization:Enabled</c>.
    /// </summary>
    /// <remarks>
    /// A section name can itself contain a colon (<c>Mdm:Synchronization</c>), so the section is
    /// found by every prefix of the key, longest first.
    /// </remarks>
    public static SettingFieldDefinition? FindField(string key)
    {
        for (var separatorIndex = key.LastIndexOf(':');
             separatorIndex > 0;
             separatorIndex = key.LastIndexOf(':', separatorIndex - 1))
        {
            if (FindSection(key[..separatorIndex])?.FindField(key) is { } field)
            {
                return field;
            }
        }

        return null;
    }

    private static SettingSectionDefinition DailyReport(string sectionName, Type optionsType, string title, string description) =>
        new(
            sectionName,
            optionsType,
            SettingSectionKind.ScheduledEmail,
            title,
            description,
            enabledProperty: nameof(DailyAssetReportOptions.Enabled),
            scheduleProperty: nameof(DailyAssetReportOptions.CronExpression),
            timeZoneProperty: nameof(DailyAssetReportOptions.TimeZoneId),
            testModeProperty: nameof(DailyAssetReportOptions.TestMode),
            intervalProperty: null,
            [
                (nameof(DailyAssetReportOptions.Enabled), "Engedélyezve", SettingValueType.Boolean, ScheduleGroup, null),
                (nameof(DailyAssetReportOptions.CronExpression), "Ütemezés", SettingValueType.Schedule, ScheduleGroup, null),
                (nameof(DailyAssetReportOptions.TimeZoneId), "Időzóna", SettingValueType.TimeZone, ScheduleGroup, null),
                (nameof(DailyAssetReportOptions.RecipientAddressesTemplate), "Címzett sablonok", SettingValueType.EmailAddressList, RecipientsGroup, StorePlaceholderHint),
                (nameof(DailyAssetReportOptions.SubjectTemplate), "Tárgy sablon", SettingValueType.Text, RecipientsGroup, StorePlaceholderHint),
                (nameof(DailyAssetReportOptions.SendEmptyReports), "Üres riport küldése", SettingValueType.Boolean, RecipientsGroup, "Akkor is megy levél, ha az áruházban nincs nem leadott eszköz."),
                (nameof(DailyAssetReportOptions.TestMode), "Teszt mód", SettingValueType.Boolean, TestModeGroup, "Bekapcsolva a riport csak a teszt címzetteknek megy ki."),
                (nameof(DailyAssetReportOptions.TestRecipientAddressesTemplate), "Teszt címzett sablonok", SettingValueType.EmailAddressList, TestModeGroup, StorePlaceholderHint),
            ]);
}
