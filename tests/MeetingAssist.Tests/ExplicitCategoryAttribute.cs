namespace MeetingAssist.Tests;

/// <summary>Skips the test unless the run filters explicitly for its category (<c>--filter "TestCategory=Audio"</c>).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ExplicitCategoryAttribute : ConditionBaseAttribute
{
    private readonly string category;

    public ExplicitCategoryAttribute(string category)
        : base(ConditionMode.Include)
    {
        this.category = category;
        IgnoreMessage = $"Runs only with --filter \"TestCategory={category}\".";
    }

    public override string GroupName => nameof(ExplicitCategoryAttribute);

    public override bool IsConditionMet => Environment.GetCommandLineArgs().Any(arg => arg.Contains($"TestCategory={category}", StringComparison.Ordinal));
}
