using System.Xml.Linq;

namespace MeetingNotes.Tests.Store;

[TestClass]
public sealed class StorePackageTests
{
    internal static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MeetingNotes.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    private static string Read(string relativePath) => File.ReadAllText(Path.Combine(Root, relativePath));

    private static XElement Manifest() => XDocument.Parse(Read("src/MeetingNotes.App/Package.appxmanifest")).Root!;

    private static IEnumerable<XElement> Descendants(XElement root, string name) =>
        root.Descendants().Where(element => element.Name.LocalName == name);

    [TestMethod]
    public void Build_script_passes_the_version_to_the_build()
    {
        StringAssert.Contains(Read("scripts/build-msix.ps1"), "\"-p:Version=$Version\"");
    }

    [TestMethod]
    public void Manifest_declares_name_language_and_capabilities()
    {
        var manifest = Manifest();

        // The name reserved in the Partner Center; the store rejects any other.
        Assert.AreEqual("meeting-notes", Descendants(manifest, "DisplayName").First().Value);
        Assert.AreEqual("meeting-notes", (string?)Descendants(manifest, "VisualElements").First().Attribute("DisplayName"));
        Assert.AreEqual("meeting-notes", (string?)Descendants(manifest, "StartupTask").First().Attribute("DisplayName"));
        Assert.IsTrue(Descendants(manifest, "Resource").Any(resource => (string?)resource.Attribute("Language") == "de-DE"));
        CollectionAssert.IsSubsetOf(
            new[] { "runFullTrust", "internetClient", "microphone" },
            Descendants(manifest, "Capability").Concat(Descendants(manifest, "DeviceCapability")).Select(capability => (string)capability.Attribute("Name")!).ToArray());
        Assert.AreEqual("x64", (string?)Descendants(manifest, "Identity").First().Attribute("ProcessorArchitecture"));
    }

    [TestMethod]
    public void Manifest_carries_the_partner_center_identity()
    {
        var manifest = Manifest();
        var identity = Descendants(manifest, "Identity").First();

        Assert.AreEqual("StefanWendrich.meeting-notes", (string?)identity.Attribute("Name"));
        Assert.AreEqual("CN=E1C64AE3-6557-4B03-9B72-9599D8A81A65", (string?)identity.Attribute("Publisher"));
        Assert.AreEqual("Stefan Wendrich", Descendants(manifest, "PublisherDisplayName").First().Value);
    }

    [TestMethod]
    public void Manifest_declares_disabled_startup_task()
    {
        var task = Descendants(Manifest(), "StartupTask").Single();

        Assert.AreEqual("MeetingNotesStartup", (string?)task.Attribute("TaskId"));
        Assert.AreEqual("false", (string?)task.Attribute("Enabled"));
    }

    // Packaged, registering for notifications fails at start without a COM server for the toast activator.
    [TestMethod]
    public void Manifest_declares_the_com_server_that_notifications_need_in_a_package()
    {
        var manifest = Manifest();
        var activator = Descendants(manifest, "ToastNotificationActivation").Single();
        var server = Descendants(manifest, "ExeServer").Single();

        Assert.AreEqual("windows.toastNotificationActivation", (string?)activator.Parent!.Attribute("Category"));
        Assert.AreEqual("windows.comServer", (string?)server.Parent!.Parent!.Attribute("Category"));
        Assert.AreEqual("MeetingNotes.App.exe", (string?)server.Attribute("Executable"));
        Assert.AreEqual("----AppNotificationActivated:", (string?)server.Attribute("Arguments"));
        var classId = (string?)Descendants(server, "Class").Single().Attribute("Id");
        Assert.IsTrue(Guid.TryParse(classId, out _), "Class id must be a GUID.");
        Assert.AreEqual(classId, (string?)activator.Attribute("ToastActivatorCLSID"));
        CollectionAssert.IsSubsetOf(new[] { "com", "desktop" }, ((string)manifest.Attribute("IgnorableNamespaces")!).Split(' '));
    }

    [TestMethod]
    public void Privacy_statement_names_every_data_kind_location_and_transfer()
    {
        var text = Read("docs/datenschutz.md");

        foreach (var term in new[] { "Audio", "Transkript", "Zusammenfassung", "Einstellungen", "OpenAI-Schlüssel", "Anmeldeinformationsverwaltung", "30 Tage", "Training", "Telemetrie", "Löschfrist", "§ 201 StGB", "<Kontakt>" })
        {
            StringAssert.Contains(text, term);
        }
    }

    [TestMethod]
    public void Store_listing_contains_every_part()
    {
        var text = Read("docs/store/eintrag-de.md");

        foreach (var heading in new[] { "Kurzbeschreibung", "Beschreibung", "Funktionen", "Schlagworte", "Hinweise für die Store-Prüfer" })
        {
            StringAssert.Contains(text, heading);
        }
    }

    [TestMethod]
    public void Ci_workflow_checks_every_push_and_builds_the_package()
    {
        var text = Read(".github/workflows/ci.yml");

        foreach (var term in new[] { "push:", "pull_request:", "windows-latest", "contents: read", "scripts/check.ps1 -SkipE2E", "scripts/build-msix.ps1", "upload-artifact" })
        {
            StringAssert.Contains(text, term);
        }
    }

    [TestMethod]
    public void Release_workflow_stops_without_store_secrets_before_publishing()
    {
        var text = Read(".github/workflows/release.yml");

        foreach (var term in new[] { "v*", "workflow_dispatch", "contents: read", "scripts/check.ps1 -SkipE2E", "scripts/build-msix.ps1", "microsoft-store-apppublisher@v1.4", "STORE_TENANT_ID", "STORE_CLIENT_ID", "STORE_CLIENT_SECRET", "STORE_SELLER_ID", "STORE_PRODUCT_ID", "STORE_IDENTITY_NAME", "STORE_PUBLISHER", "STORE_PUBLISHER_DISPLAY_NAME" })
        {
            StringAssert.Contains(text, term);
        }
    }

    [TestMethod]
    public void Release_workflow_keeps_secrets_out_of_job_env()
    {
        var lines = ReleaseLines();

        Assert.IsFalse(lines.Any(line => line == "    env:"), "Job-wide env would expose the Store secrets to every step.");
        Assert.IsFalse(lines.Any(line => line.Contains("dry_run")), "workflow_dispatch is always a dry run; no input needed.");
    }

    [TestMethod]
    public void Release_workflow_passes_context_values_to_scripts_only_through_env()
    {
        var lines = ReleaseLines();
        var offenders = new List<string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].TrimStart();
            if (!trimmed.StartsWith("run:", StringComparison.Ordinal))
            {
                continue;
            }

            var indent = lines[i].Length - trimmed.Length;
            var block = new List<string> { trimmed };
            for (var j = i + 1; j < lines.Length && (lines[j].Trim().Length == 0 || lines[j].Length - lines[j].TrimStart().Length > indent); j++)
            {
                block.Add(lines[j]);
            }

            offenders.AddRange(block.Where(line => line.Contains("${{")));
        }

        CollectionAssert.AreEqual(Array.Empty<string>(), offenders, "Expressions inside run: allow script injection.");
    }

    [TestMethod]
    public void Release_workflow_publishes_only_for_tags_with_all_required_values()
    {
        var lines = ReleaseLines();
        var conditions = lines.Where(line => line.Contains("steps.store.outputs.ready")).ToArray();

        Assert.IsTrue(conditions.Length >= 2);
        Assert.IsTrue(conditions.All(line => line.Contains("github.ref_type == 'tag'")), "Publishing steps must require a tag.");
        var missing = lines.Single(line => line.Contains("$missing ="));
        foreach (var name in new[] { "STORE_IDENTITY_NAME", "STORE_PUBLISHER", "STORE_PUBLISHER_DISPLAY_NAME" })
        {
            StringAssert.Contains(missing, "'" + name + "'");
        }
    }

    private static string[] ReleaseLines() =>
        Read(".github/workflows/release.yml").Split('\n').Select(line => line.TrimEnd('\r')).ToArray();

    [TestMethod]
    public void Readme_covers_purpose_install_development_release_and_privacy()
    {
        var text = Read("README.md");

        foreach (var term in new[] { "Store", "dotnet run", "git tag", "docs/datenschutz.md" })
        {
            StringAssert.Contains(text, term);
        }
    }

    [TestMethod]
    public void Privacy_statement_describes_live_transcript_voiceprints_and_meeting_detection()
    {
        var text = Read("docs/datenschutz.md");

        foreach (var term in new[] { "Stimmabdruck", "lokal", "während der Aufnahme", "Teams-Fenster" })
        {
            StringAssert.Contains(text, term);
        }
    }

    [TestMethod]
    public void Privacy_statement_says_voiceprints_stay_with_the_meeting_and_with_assigned_persons()
    {
        var text = Read("docs/datenschutz.md");

        foreach (var term in new[] { "mit dem Meeting gespeichert", "auch ohne Zuordnung", "auch wenn Sie das Meeting löschen", "Audio-Sitzung" })
        {
            StringAssert.Contains(text, term);
        }
        Assert.IsFalse(text.Contains("Dauerhaft bleiben sie nur"));
        Assert.IsFalse(text.Contains("Sprecherseite"));
    }

    [TestMethod]
    public void Store_listing_names_live_transcript_and_has_no_speaker_separation_denial()
    {
        var text = Read("docs/store/eintrag-de.md");

        StringAssert.Contains(text, "Live-Transkript");
        Assert.IsFalse(text.Contains("keine Sprechertrennung"));
    }

    [TestMethod]
    public void Project_instructions_list_current_scope_and_teams_switch()
    {
        var text = Read("CLAUDE.md");
        var scope = text.Split('\n').Single(line => line.StartsWith("- Nicht im Umfang"));

        Assert.IsFalse(scope.Contains("Live-Transkript"));
        Assert.IsFalse(scope.Contains("Trennung einzelner Sprecher"));
        StringAssert.Contains(text, "MEETINGNOTES_TEAMS_FILE");
        StringAssert.Contains(text, "0002-live-transkript-stimmen-meeting-erkennung.md");
    }

    [TestMethod]
    public void Readme_documents_teams_test_switch()
    {
        StringAssert.Contains(Read("README.md"), "MEETINGNOTES_TEAMS_FILE");
    }
}
