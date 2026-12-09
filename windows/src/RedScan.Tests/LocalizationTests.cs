using RedScan.Core;
using RedScan.Core.Probes;
using Xunit;

// Die Sprache ist global (L.Current): Tests nicht parallel laufen lassen, sonst sähen andere Tests deutsche Texte.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace RedScan.Tests;

/// <summary>Sprache: Standard Englisch, Speichern/Laden in settings.json, Kommandozeile und übersetzte Texte.</summary>
[Collection("Sprache")]
public sealed class LocalizationTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "redscan-lang-" + Guid.NewGuid().ToString("N"));
    private string SettingsPath => Path.Combine(_dir, "settings.json");

    public LocalizationTests() => L.Set(AppLanguage.English);

    public void Dispose()
    {
        L.Set(AppLanguage.English);
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public void Load_MissingFile_DefaultsToEnglish()
        => Assert.Equal(AppLanguage.English, LanguageSettings.Load(SettingsPath));

    [Theory]
    [InlineData("kaputt {")]
    [InlineData("[1,2]")]
    [InlineData("{ \"language\": \"fr\" }")]
    [InlineData("{ \"language\": 1 }")]
    [InlineData("{ \"theme\": \"light\" }")]
    public void Load_InvalidOrMissingValue_DefaultsToEnglish(string content)
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(SettingsPath, content);
        Assert.Equal(AppLanguage.English, LanguageSettings.Load(SettingsPath));
    }

    [Fact]
    public void SaveAndLoad_RoundTrip()
    {
        LanguageSettings.Save(SettingsPath, AppLanguage.German);
        Assert.Equal(AppLanguage.German, LanguageSettings.Load(SettingsPath));
        LanguageSettings.Save(SettingsPath, AppLanguage.English);
        Assert.Equal(AppLanguage.English, LanguageSettings.Load(SettingsPath));
    }

    [Fact]
    public void LoadSaved_WithoutChoice_IsNull()
    {
        Assert.Null(LanguageSettings.LoadSaved(SettingsPath));
        ThemeSettings.Save(SettingsPath, AppTheme.Light);
        Assert.Null(LanguageSettings.LoadSaved(SettingsPath));
        LanguageSettings.Save(SettingsPath, AppLanguage.German);
        Assert.Equal(AppLanguage.German, LanguageSettings.LoadSaved(SettingsPath));
    }

    [Fact]
    public void Resolve_DefaultIsEnglish()
        => Assert.Equal((AppLanguage.English, "Standard", false), LanguageSettings.Resolve(null, null, null));

    [Fact]
    public void Resolve_NewInstall_BeatsEarlierChoiceInApp()
        => Assert.Equal((AppLanguage.German, "Installer", true),
            LanguageSettings.Resolve(null, AppLanguage.English, AppLanguage.German, "20261209-1", null));

    [Fact]
    public void Resolve_NewUpdate_BeatsChoiceFromPreviousInstall()
        => Assert.Equal((AppLanguage.German, "Installer", true),
            LanguageSettings.Resolve(null, AppLanguage.English, AppLanguage.German, "20261209-2", "20261209-1"));

    [Fact]
    public void Resolve_ChoiceInApp_BeatsAlreadyAppliedInstall()
        => Assert.Equal((AppLanguage.English, "Einstellungen", false),
            LanguageSettings.Resolve(null, AppLanguage.English, AppLanguage.German, "20261209-1", "20261209-1"));

    [Fact]
    public void Resolve_InstallerWithoutId_OnlyWhenNothingSaved()
    {
        Assert.Equal((AppLanguage.German, "Installer", false), LanguageSettings.Resolve(null, null, AppLanguage.German));
        Assert.Equal((AppLanguage.English, "Einstellungen", false), LanguageSettings.Resolve(null, AppLanguage.English, AppLanguage.German));
    }

    [Fact]
    public void Resolve_CommandLine_BeatsEverything()
        => Assert.Equal((AppLanguage.English, "Kommandozeile", false),
            LanguageSettings.Resolve(AppLanguage.English, AppLanguage.German, AppLanguage.German, "20261209-1", null));

    [Fact]
    public void ApplyInstaller_SavesLanguageAndId_KeepsTheme()
    {
        ThemeSettings.Save(SettingsPath, AppTheme.Light);
        LanguageSettings.Save(SettingsPath, AppLanguage.English);
        LanguageSettings.ApplyInstaller(SettingsPath, AppLanguage.German, "20261209-1");
        Assert.Equal(AppLanguage.German, LanguageSettings.LoadSaved(SettingsPath));
        Assert.Equal("20261209-1", LanguageSettings.LoadAppliedInstall(SettingsPath));
        Assert.Equal(AppTheme.Light, ThemeSettings.Load(SettingsPath));
    }

    [Fact]
    public void Theme_And_Language_ShareSettingsFile()
    {
        ThemeSettings.Save(SettingsPath, AppTheme.Light);
        LanguageSettings.Save(SettingsPath, AppLanguage.German);
        Assert.Equal(AppTheme.Light, ThemeSettings.Load(SettingsPath));
        Assert.Equal(AppLanguage.German, LanguageSettings.Load(SettingsPath));
        Assert.Contains("\"language\": \"de\"", File.ReadAllText(SettingsPath));
    }

    [Theory]
    [InlineData(new[] { "--lang", "de" }, AppLanguage.German)]
    [InlineData(new[] { "--autoscan", "--lang", "EN" }, AppLanguage.English)]
    [InlineData(new[] { "--language", "deutsch" }, AppLanguage.German)]
    public void FromArgs_Parses(string[] args, AppLanguage expected)
        => Assert.Equal(expected, LanguageSettings.FromArgs(args));

    [Theory]
    [InlineData("")]
    [InlineData("--lang")]
    [InlineData("--lang fr")]
    public void FromArgs_MissingOrInvalid_IsNull(string commandLine)
        => Assert.Null(LanguageSettings.FromArgs(commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries)));

    [Fact]
    public void Texts_FollowCurrentLanguage()
    {
        Assert.Equal("Settings", Tx.Settings);
        Assert.Equal("Printer", DeviceKind.Printer.Label());
        Assert.Equal("Printer (IPP)", BonjourTypes.Label("_ipp._tcp"));
        Assert.Equal("RDP (Remote Desktop)", Ports.Label(3389));
        Assert.Equal("3 devices", Tx.DeviceCount(3));
        Assert.Equal("Dec 8, 2026, 14:30", L.Date(new DateTime(2026, 12, 8, 14, 30, 0)));

        L.Set(AppLanguage.German);
        Assert.Equal("Einstellungen", Tx.Settings);
        Assert.Equal("Drucker", DeviceKind.Printer.Label());
        Assert.Equal("Drucker (IPP)", BonjourTypes.Label("_ipp._tcp"));
        Assert.Equal("RDP (Remotedesktop)", Ports.Label(3389));
        Assert.Equal("3 Geräte", Tx.DeviceCount(3));
        Assert.Equal("08.12.2026 14:30", L.Date(new DateTime(2026, 12, 8, 14, 30, 0)));
        Assert.Equal("Deutsch", Tx.German);
        Assert.Equal("English", Tx.English);
    }

    [Fact]
    public void Phase_And_Device_TextsSwitchLive()
    {
        var scanner = new Scanner();
        Assert.Equal("Ready", scanner.Phase);
        var d = new Device { Ip = "10.0.0.5", Vendor = "ACME, Inc." };
        Assert.Equal("ACME device", d.DisplayName);
        Assert.Equal("0 ports", d.PortCountText);

        L.Set(AppLanguage.German);
        Assert.Equal("Bereit", scanner.Phase);
        Assert.Equal("ACME-Gerät", d.DisplayName);
        Assert.Equal("0 Ports", d.PortCountText);
    }

    [Fact]
    public void Set_RaisesChangedOnlyOnChange()
    {
        int n = 0;
        void Count() => n++;
        L.Changed += Count;
        try
        {
            L.Set(AppLanguage.English);
            L.Set(AppLanguage.German);
            L.Set(AppLanguage.German);
            Assert.Equal(1, n);
        }
        finally { L.Changed -= Count; }
    }
}
