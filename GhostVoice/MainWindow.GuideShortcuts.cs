using GhostVoice.Utils;
using System.Windows.Input;

namespace GhostVoice;

public sealed partial class MainWindow
{
    private void MainWindow_KeyDown(object sender, KeyEventArgs e)
    {
        if (viewModel.GuideVisibility != System.Windows.Visibility.Visible)
            return;

        switch (e.Key)
        {
            case Key.Left:
                viewModel.PreviousStepCommand.Execute(null);
                e.Handled = true;
                LogUtils.UserAction("Guide shortcut previous step requested.");
                break;
            case Key.Right:
                viewModel.NextStepCommand.Execute(null);
                e.Handled = true;
                LogUtils.UserAction("Guide shortcut next step requested.");
                break;
        }
    }
}
