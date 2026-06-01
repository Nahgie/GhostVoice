namespace GhostVoice.Services;

internal static class SampleTextCatalog
{
    public static string GetForLanguage(string languageCode) => languageCode switch
    {
        "ko-KR" => "안녕하세요. 이 프로필의 샘플 음성입니다.",
        "en-US" or "en-GB" or "en-CA" or "en-AU" or "en-PH" or "en-SG" =>
            "Hello. This is a sample voice for this profile.",
        "ja-JP" => "こんにちは。このプロフィールのサンプル音声です。",
        "zh-CN" => "你好。这是此配置文件的示例语音。",
        "zh-HK" => "你好。呢個係此設定檔嘅範例語音。",
        "zh-TW" => "您好。這是這個設定檔的範例語音。",
        "th-TH" => "สวัสดีค่ะ นี่คือเสียงตัวอย่างสำหรับโปรไฟล์นี้",
        "vi-VN" => "Xin chào. Đây là giọng mẫu cho hồ sơ này.",
        "fil-PH" => "Kumusta. Ito ay sample na boses para sa profile na ito.",
        "id-ID" => "Halo. Ini adalah contoh suara untuk profil ini.",
        "ms-MY" => "Helo. Ini ialah suara contoh untuk profil ini.",
        "ru-RU" => "Здравствуйте. Это пример голоса для этого профиля.",
        "es-ES" => "Hola. Esta es una voz de muestra para este perfil.",
        "fr-FR" => "Bonjour. Ceci est une voix d'exemple pour ce profil.",
        "de-DE" => "Hallo. Dies ist eine Beispielstimme für dieses Profil.",
        "hi-IN" => "नमस्ते। यह इस प्रोफ़ाइल की नमूना आवाज़ है।",
        "it-IT" => "Ciao. Questa e una voce di esempio per questo profilo.",
        "pt-BR" => "Ola. Esta e uma voz de exemplo para este perfil.",
        _ => "Hello. This is a sample voice for this profile.",
    };
}
