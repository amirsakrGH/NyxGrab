namespace NyxGrab.Helpers;

/// <summary>Maps yt-dlp stderr text to a short Arabic message.</summary>
public static class ErrorTranslator
{
    static readonly (string Needle, string Message)[] Map =
    [
        // Chromium browsers: the cookie DB is locked while the browser runs, and app-bound encryption blocks reading it
        ("Could not copy Chrome cookie database", "تعذّر قراءة Cookies من المتصفح لأنه مفتوح. أغلقه تماماً، أو اختر Firefox أو ملف cookies.txt من الإعدادات > الشبكة."),
        ("Failed to decrypt with DPAPI", "لا يمكن قراءة Cookies من Chrome أو Edge (المتصفح يشفّرها). اختر Firefox أو ملف cookies.txt من الإعدادات > الشبكة."),
        ("Sign in to confirm", "يوتيوب يطلب تأكيد أنك لست روبوتاً. اختر مصدر Cookies من الإعدادات > الشبكة."),
        ("confirm your age", "الفيديو مقيّد بالعمر. فعّل Cookies من المتصفح بعد تسجيل الدخول."),
        ("Private video", "هذا الفيديو خاص."),
        ("members-only", "هذا الفيديو لأعضاء القناة فقط."),
        ("Video unavailable", "الفيديو غير متاح."),
        ("not available in your country", "الفيديو غير متاح في بلدك."),
        ("Unsupported URL", "الرابط غير صالح أو غير مدعوم."),
        ("is not a valid URL", "الرابط غير صالح."),
        ("HTTP Error 429", "طلبات كثيرة من يوتيوب. انتظر قليلاً أو استخدم Cookies."),
        ("HTTP Error 403", "رفض يوتيوب الطلب (403) رغم إعادة المحاولة. اضغط إعادة المحاولة لاحقاً، أو حدّث محرك التحميل، أو استخدم Cookies."),
        ("Unable to download", "تعذّر الاتصال. تحقق من الإنترنت."),
        ("getaddrinfo failed", "لا يوجد اتصال بالإنترنت."),
        ("Temporary failure in name resolution", "لا يوجد اتصال بالإنترنت."),
        ("timed out", "انتهت مهلة الاتصال."),
    ];

    public static string Translate(string stderr)
    {
        foreach (var (needle, message) in Map)
            if (stderr.Contains(needle, StringComparison.OrdinalIgnoreCase)) return message;
        var last = stderr.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
        return string.IsNullOrEmpty(last) ? "حدث خطأ غير معروف." : $"خطأ: {last}";
    }
}
