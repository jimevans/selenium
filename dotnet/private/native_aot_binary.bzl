"""Rule for compiling a .NET project to a native application."""

load("@rules_dotnet//dotnet/private:providers.bzl", "DotnetAssemblyRuntimeInfo")

_COMPILER = "microsoft.dotnet.ilcompiler."

# The packages come from a local folder, so that the build does not need the network.
_SCRIPT = """
set -euo pipefail
WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
mkdir "$WORK/src" "$WORK/lib" "$WORK/feed"
cp -L {srcs} "$WORK/src/"
cp -L {libs} "$WORK/lib/"
cp -L {packages} "$WORK/feed/"
cat > "$WORK/nuget.config" <<EOF
<configuration><packageSources><clear/><add key="local" value="$WORK/feed"/></packageSources></configuration>
EOF

export HOME="$WORK/home" DOTNET_CLI_HOME="$WORK/home" NUGET_PACKAGES="$WORK/packages"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
# Otherwise compiler processes outlive the action.
export MSBUILDDISABLENODEREUSE=1 UseSharedCompilation=false
# Bazel-bundled SDK ref packs lack prune metadata; opt out of NETSDK1226.
export AllowMissingPrunePackageData=true

if ! "{dotnet}" publish "$WORK/src/{project}" -r {runtime_identifier} -o "$WORK/out" --configfile "$WORK/nuget.config" \\
    -p:SeleniumAssemblies="$WORK/lib" -p:AssemblyName=app -p:RuntimeFrameworkVersion={version} \\
    -p:DisableTransitiveFrameworkReferenceDownloads=true > "$WORK/log" 2>&1; then
    cat "$WORK/log" >&2
    exit 1
fi
cp "$WORK/out/app" "{output}"
"""

def _quote(files):
    return " ".join(["'%s'" % file.path for file in files])

def _native_aot_binary_impl(ctx):
    toolchain = ctx.toolchains["@rules_dotnet//dotnet:toolchain_type"]
    dotnet = toolchain.runtime.files_to_run
    packages = [file for file in ctx.files.packages if file.extension == "nupkg"]
    versions = [
        package.basename[len(_COMPILER):-len(".nupkg")]
        for package in packages
        if package.basename.startswith(_COMPILER)
    ]
    if len(versions) != 1:
        fail("packages must include Microsoft.DotNet.ILCompiler")

    libs = []
    for dep in ctx.attr.deps:
        info = dep[DotnetAssemblyRuntimeInfo]
        libs += info.libs
        for transitive in info.deps.to_list():
            libs += transitive.libs

    output = ctx.actions.declare_file(ctx.label.name)
    ctx.actions.run_shell(
        outputs = [output],
        inputs = ctx.files.srcs + [ctx.file.project] + libs + packages,
        tools = [dotnet, toolchain.runtime.default_runfiles.files],
        command = _SCRIPT.format(
            dotnet = dotnet.executable.path,
            libs = _quote(libs),
            output = output.path,
            packages = _quote(packages),
            project = ctx.file.project.basename,
            runtime_identifier = ctx.attr.runtime_identifier,
            srcs = _quote(ctx.files.srcs + [ctx.file.project]),
            version = versions[0],
        ),
        mnemonic = "NativeAotCompile",
        progress_message = "Compiling %{label} to native code",
        # Links with the C compiler on the PATH.
        use_default_shell_env = True,
        execution_requirements = {"no-remote": "1"},
    )
    return [DefaultInfo(executable = output, files = depset([output]))]

native_aot_binary = rule(
    implementation = _native_aot_binary_impl,
    doc = "Publishes a project with PublishAot. It needs a C compiler on the PATH, for linking.",
    attrs = {
        "deps": attr.label_list(
            doc = "Assemblies that the project references through the SeleniumAssemblies property.",
            providers = [DotnetAssemblyRuntimeInfo],
        ),
        "packages": attr.label_list(
            doc = "The files of the compiler and runtime packages, all of one version.",
            allow_files = True,
        ),
        "project": attr.label(allow_single_file = [".csproj"], mandatory = True),
        "runtime_identifier": attr.string(mandatory = True),
        "srcs": attr.label_list(allow_files = [".cs"]),
    },
    executable = True,
    toolchains = ["@rules_dotnet//dotnet:toolchain_type"],
)
