using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;
using StreamIO.Shared;

namespace StreamIO.Host
{
    public class VirtualGamepad : IDisposable
    {
        private readonly ViGEmClient mClient;
        private readonly IXbox360Controller mController;
        private bool mbDisposed;

        public VirtualGamepad()
        {
            ViGEmClient? clientOrNull = null;
            try
            {
                clientOrNull = new ViGEmClient();
                mClient = clientOrNull;
                mController = mClient.CreateXbox360Controller();
                mController.AutoSubmitReport = false;
                mController.Connect();
            }
            catch (Exception exception)
            {
                clientOrNull?.Dispose();
                throw new InvalidOperationException("가상 Xbox 패드를 만들지 못했습니다. ViGEmBus 설치 상태를 확인하세요. " + exception.Message, exception);
            }
        }

        public void Update(ControllerPacket packet)
        {
            HashSet<int> buttons = new HashSet<int>(packet.Buttons);
            mController.ResetReport();
            mController.SetButtonState(Xbox360Button.A, buttons.Contains(96));
            mController.SetButtonState(Xbox360Button.B, buttons.Contains(97));
            mController.SetButtonState(Xbox360Button.X, buttons.Contains(99));
            mController.SetButtonState(Xbox360Button.Y, buttons.Contains(100));
            mController.SetButtonState(Xbox360Button.LeftShoulder, buttons.Contains(102));
            mController.SetButtonState(Xbox360Button.RightShoulder, buttons.Contains(103));
            mController.SetButtonState(Xbox360Button.LeftThumb, buttons.Contains(106));
            mController.SetButtonState(Xbox360Button.RightThumb, buttons.Contains(107));
            mController.SetButtonState(Xbox360Button.Start, buttons.Contains(108));
            mController.SetButtonState(Xbox360Button.Back, buttons.Contains(109));
            mController.SetButtonState(Xbox360Button.Guide, buttons.Contains(110));
            mController.SetButtonState(Xbox360Button.Up, buttons.Contains(19) || packet.HatY < -0.5F);
            mController.SetButtonState(Xbox360Button.Down, buttons.Contains(20) || packet.HatY > 0.5F);
            mController.SetButtonState(Xbox360Button.Left, buttons.Contains(21) || packet.HatX < -0.5F);
            mController.SetButtonState(Xbox360Button.Right, buttons.Contains(22) || packet.HatX > 0.5F);

            mController.SetAxisValue(Xbox360Axis.LeftThumbX, toAxis(packet.LeftX));
            mController.SetAxisValue(Xbox360Axis.LeftThumbY, toAxis(-packet.LeftY));
            mController.SetAxisValue(Xbox360Axis.RightThumbX, toAxis(packet.RightX));
            mController.SetAxisValue(Xbox360Axis.RightThumbY, toAxis(-packet.RightY));
            mController.SetSliderValue(Xbox360Slider.LeftTrigger, toTrigger(packet.LeftTrigger, buttons.Contains(104)));
            mController.SetSliderValue(Xbox360Slider.RightTrigger, toTrigger(packet.RightTrigger, buttons.Contains(105)));
            mController.SubmitReport();
        }

        public void Reset()
        {
            mController.ResetReport();
            mController.SubmitReport();
        }

        public void Dispose()
        {
            if (mbDisposed)
            {
                return;
            }
            mbDisposed = true;
            try
            {
                mController.Disconnect();
            }
            finally
            {
                mClient.Dispose();
            }
        }

        private static short toAxis(float value)
        {
            float clamped = Math.Clamp(value, -1F, 1F);
            return (short)Math.Round(clamped < 0 ? clamped * 32768F : clamped * 32767F);
        }

        private static byte toTrigger(float value, bool bPressed)
        {
            if (bPressed)
            {
                return byte.MaxValue;
            }
            return (byte)Math.Round(Math.Clamp(value, 0F, 1F) * byte.MaxValue);
        }
    }
}
