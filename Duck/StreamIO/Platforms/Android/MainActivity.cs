using Android.App;
using Android.Content.PM;
using Android.Views;

namespace StreamIO
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true,
        LaunchMode = LaunchMode.SingleTop,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density,
        ScreenOrientation = ScreenOrientation.ReverseLandscape)]
    public class MainActivity : MauiAppCompatActivity
    {
        public static event Action<int, bool, string>? ButtonChanged;
        public static event Action<float, float, float, float, float, float, float, float, string>? MotionChanged;

        public override bool DispatchKeyEvent(KeyEvent? keyEvent)
        {
            if (keyEvent != null && isGameController((int)keyEvent.Source) &&
                isControllerButton((int)keyEvent.KeyCode) &&
                (keyEvent.Action == KeyEventActions.Down || keyEvent.Action == KeyEventActions.Up))
            {
                ButtonChanged?.Invoke((int)keyEvent.KeyCode, keyEvent.Action == KeyEventActions.Down,
                    keyEvent.Device?.Name ?? "게임 컨트롤러");
                return true;
            }

            return base.DispatchKeyEvent(keyEvent);
        }

        public override bool OnGenericMotionEvent(MotionEvent? motionEvent)
        {
            if (motionEvent != null && ((int)motionEvent.Source & 0x01000010) == 0x01000010 &&
                motionEvent.Action == MotionEventActions.Move)
            {
                float leftX = getAxis(motionEvent, 0);
                float leftY = getAxis(motionEvent, 1);
                bool bHasZ = motionEvent.Device?.GetMotionRange((Axis)11, motionEvent.Source) != null;
                float rightX = getAxis(motionEvent, bHasZ ? 11 : 12);
                float rightY = getAxis(motionEvent, bHasZ ? 14 : 13);
                float leftTrigger = getTrigger(motionEvent, 17, 23);
                float rightTrigger = getTrigger(motionEvent, 18, 22);
                MotionChanged?.Invoke(leftX, leftY, rightX, rightY, leftTrigger, rightTrigger,
                    getAxis(motionEvent, 15), getAxis(motionEvent, 16),
                    motionEvent.Device?.Name ?? "게임 컨트롤러");
                return true;
            }

            return base.OnGenericMotionEvent(motionEvent);
        }

        private static bool isGameController(int source)
        {
            return (source & 0x00000401) == 0x00000401 ||
                (source & 0x00000201) == 0x00000201 ||
                (source & 0x01000010) == 0x01000010;
        }

        private static bool isControllerButton(int keyCode)
        {
            return (keyCode >= 96 && keyCode <= 110) || (keyCode >= 19 && keyCode <= 22);
        }

        private static float getAxis(MotionEvent motionEvent, int axis)
        {
            float value = motionEvent.GetAxisValue((Axis)axis);
            return Math.Clamp(value, -1F, 1F);
        }

        private static float getTrigger(MotionEvent motionEvent, int primaryAxis, int secondaryAxis)
        {
            bool bHasPrimary = motionEvent.Device?.GetMotionRange((Axis)primaryAxis, motionEvent.Source) != null;
            float value = motionEvent.GetAxisValue((Axis)(bHasPrimary ? primaryAxis : secondaryAxis));
            return Math.Clamp(value, 0F, 1F);
        }
    }
}
