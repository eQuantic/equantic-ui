namespace eQuantic.UI.Design.Operations;

/// <summary><c>initialize</c>: builds the project's compilation once, from its directory, its reference list and its generated sources.</summary>
internal sealed class InitializeOperation : IDesignOperation
{
    public string Method => "initialize";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Initialize(
            Parameter.Required(parameters.ProjectDir, "projectDir"),
            parameters.RefsFile,
            parameters.GeneratedDir,
            parameters.RuntimeModules);
}
