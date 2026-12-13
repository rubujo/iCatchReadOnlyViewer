namespace iCatchReadOnlyViewer;

/// <summary>
/// 取代 LINQPad 的 <c>Dump()</c>：僅在 DEBUG 組態輸出 JSON 到偵錯輸出視窗，
/// Release 組態下呼叫（含引數運算）會被編譯器完全移除。
/// </summary>
internal static class DebugDumpExtensions
{
    private static readonly JsonSerializerOptions s_options = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    [Conditional("DEBUG")]
    public static void Dump<T>(this T value, string? title = null)
    {
        try
        {
            Debug.WriteLine($"==== {title ?? typeof(T).Name} ====");
            Debug.WriteLine(JsonSerializer.Serialize(value, s_options));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Dump 失敗] {ex.Message}");
        }
    }
}
