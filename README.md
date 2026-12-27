# AppCore

AppCore provides a Unity 2022.3 package and five .NET Standard 2.1 libraries. The Unity package includes the compiled libraries under `app.core/Runtime/Plugins`.

## Install in Unity

In Package Manager, choose **Add package from git URL** and enter

```text
https://github.com/mice/app-core.git?path=/app.core
```

To pin a revision, append `#` followed by the commit SHA. For local development, choose **Add package from disk** and select `app.core/package.json`.

## Build the libraries

Run the following command from the repository root with a .NET SDK installed.

```sh
dotnet build source/AppCore.sln -c Release
```

| Project | Purpose |
| --- | --- |
| Activity | Activity schedules and recurring windows |
| AppCore.Abstractions | Shared contracts, logging callbacks, events and byte buffers |
| Timer.Core | Timer scheduling with a host-provided driver |
| Sherlog.Core | Logging contracts and formatting |
| Sherlog | Log output and file handling |

A solution build leaves the bundled Unity plugins unchanged. To refresh them after editing the libraries, run the publish targets below. Sherlog also publishes Sherlog.Core, and Timer.Core publishes both Release and Diagnostics.

```sh
dotnet build source/Activity/Activity.csproj -c Release -t:PublishUnityPlugin
dotnet build source/AppCore.Abstractions/AppCore.Abstractions.csproj -c Release -t:PublishUnityPlugin
dotnet build source/Sherlog/Sherlog.csproj -c Release -t:PublishUnityPlugin
dotnet build source/Timer.Core/Timer.Core.csproj -c Release -t:PublishUnityPlugin
```
