namespace PlinthRhino.Logic;

public static class Consent
{
    /// <summary>The text of the dialog shown before anything leaves the machine. Names what is sent and where.</summary>
    public static string Text(Uri origin, int objectCount, string fileName, long bytes) =>
        $"Send {objectCount} selected object{(objectCount == 1 ? "" : "s")} to Plinth?\n\n" +
        $"What is sent: a copy of the selection as \"{fileName}\" ({FormatSize(bytes)}), including its layers, names, materials and blocks.\n" +
        $"Where: {origin.Host}, to the Plinth account you sign in with in your browser.\n\n" +
        "Nothing else is read or sent. Your Rhino file is not changed.";

    public static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} bytes",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        _ => $"{bytes / 1048576.0:0.#} MB",
    };
}
