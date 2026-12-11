namespace SynapseAdmin.Components.Pages
{
    public partial class About
    {
        // The upstream projects and the forks the app is built from (the LibMatrix and ArcaneLibs submodules), as
        // THIRD-PARTY-NOTICES.md names them. That file stays the only full list of third-party components (#709).
        internal const string LibMatrixUrl = "https://github.com/Rory-LibMatrix/LibMatrix";
        internal const string LibMatrixForkRepositoryUrl = "https://github.com/benjamin-aicheler/LibMatrix";
        internal const string LibMatrixForkBranch = "SynapseAdmin.NET";
        internal const string LibMatrixForkUrl = LibMatrixForkRepositoryUrl + "/tree/" + LibMatrixForkBranch;
        internal const string ArcaneLibsUrl = "https://github.com/TheArcaneBrony/ArcaneLibs";
        internal const string ArcaneLibsForkUrl = "https://github.com/benjamin-aicheler/ArcaneLibs";
        internal const string SourceCodeUrl = "https://github.com/benjamin-aicheler/SynapseAdmin.NET";
        internal const string ThirdPartyNoticesUrl = SourceCodeUrl + "/blob/main/THIRD-PARTY-NOTICES.md";
    }
}
