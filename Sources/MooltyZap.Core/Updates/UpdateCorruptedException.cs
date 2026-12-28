using MooltyZap.Core.Localization;

namespace MooltyZap.Core.Updates;

public sealed class UpdateCorruptedException() : Exception(Strings.Update_Corrupted);
