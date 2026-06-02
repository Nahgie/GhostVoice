using CommunityToolkit.Mvvm.Input;
using GhostVoice.Utils;
using System.Diagnostics;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    private const string SpellerUrl = "https://nara-speller.co.kr/speller/";
    private const string PapagoUrl = "https://papago.naver.com/";

    [RelayCommand]
    private void OpenSpeller()
    {
        LogUtils.UserAction($"Speller open requested. StepId={SelectedStep?.Id}, TextLength={StepEditingText.Length}");
        CopyScriptAndOpenUrl(
            SpellerUrl,
            "맞춤법 검사기에 붙여넣을 문장을 복사했습니다.",
            "맞춤법 검사기를 열었습니다.",
            "맞춤법 검사기 열기 실패");
    }

    [RelayCommand]
    private void OpenPapago()
    {
        LogUtils.UserAction($"Papago open requested. StepId={SelectedStep?.Id}, TextLength={StepEditingText.Length}");
        CopyScriptAndOpenUrl(
            PapagoUrl,
            "파파고에 붙여넣을 문장을 복사했습니다.",
            "파파고를 열었습니다.",
            "파파고 열기 실패");
    }

    [RelayCommand]
    private void PasteScriptFromClipboard()
    {
        LogUtils.UserAction($"Paste script from clipboard requested. StepId={SelectedStep?.Id}");
        try
        {
            if (!Clipboard.ContainsText())
            {
                StatusText = "붙여넣을 문장이 없습니다.";
                LogUtils.Warning("Paste script blocked. Clipboard has no text.");
                return;
            }

            string clipboardText = Clipboard.GetText().Trim();
            if (string.IsNullOrWhiteSpace(clipboardText))
            {
                StatusText = "붙여넣을 문장이 없습니다.";
                LogUtils.Warning("Paste script blocked. Clipboard text is empty.");
                return;
            }

            StepEditingText = clipboardText;
            StatusText = $"클립보드의 문장을 현재 {EditorScriptLabel}에 적용했습니다.";
            LogUtils.UserAction($"Script pasted from clipboard. Length={StepEditingText.Length}, Target={EditorScriptLabel}");
        }
        catch (Exception exception)
        {
            StatusText = "문장을 붙여넣지 못했습니다.";
            LogUtils.Error("Paste script from clipboard failed.", exception);
            HcMessageBox.Show(
                $"클립보드의 문장을 가져오는 중 문제가 발생했습니다.\n\n{exception.Message}",
                "붙여넣기 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void CopyScriptAndOpenUrl(
        string url,
        string copiedStatusText,
        string openedStatusText,
        string failureTitle)
    {
        try
        {
            bool hasScript = !string.IsNullOrWhiteSpace(StepEditingText);
            if (hasScript)
                Clipboard.SetText(StepEditingText.Trim());

            OpenUrl(url);
            StatusText = hasScript
                ? $"{copiedStatusText} {openedStatusText}"
                : openedStatusText;
            LogUtils.UserAction($"External writing helper opened. Url={url}, HasScript={hasScript}, TextLength={StepEditingText.Length}, Source={EditorScriptLabel}");
        }
        catch (Exception exception)
        {
            StatusText = "외부 확인 도구를 열지 못했습니다.";
            LogUtils.Error($"External writing helper open failed. Url={url}", exception);
            HcMessageBox.Show(
                $"확인 페이지를 여는 중 문제가 발생했습니다.\n\n{exception.Message}",
                failureTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true,
        });
}
