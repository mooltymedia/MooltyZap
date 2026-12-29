using System.Runtime.Versioning;

namespace MooltyZap.Core.Configuration;

[SupportedOSPlatform("windows")]
public sealed record InstanceLockResult(InstanceLock? Lock, bool ExistingWasShown);
