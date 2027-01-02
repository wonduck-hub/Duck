using HIDMaestro;
using StreamIO.Shared;

namespace StreamIO.Host
{
    public class VirtualGamepad : IDisposable
    {
        private const string PROFILE_ID = "xbox-360-wired";

        private readonly HMContext mContext;
        private readonly HMController mController;
        private bool mbDisposed;

        public VirtualGamepad()
        {
            HMContext context = new HMContext();
            try
            {
                context.LoadDefaultProfiles();
                context.InstallDriver();
                HMProfile? profileOrNull = context.GetProfile(PROFILE_ID);
                if (profileOrNull == null)
                {
                    throw new InvalidOperationException("HIDMaestro 프로필을 찾지 못했습니다: " + PROFILE_ID);
                }
                HMController controller = context.CreateController(profileOrNull);
                mContext = context;
                mController = controller;
            }
            catch (Exception exception)
            {
                context.Dispose();
                throw new InvalidOperationException("가상 Xbox 패드를 만들지 못했습니다. 관리자 권한으로 실행했는지와 HIDMaestro 드라이버 설치 상태를 확인하세요. " + exception.Message, exception);
            }
        }

        public void Update(ControllerPacket packet)
        {
            HashSet<int> buttons = new HashSet<int>(packet.Buttons);
            bool bDpadUp = buttons.Contains(19) || packet.HatY < -0.5F;
            bool bDpadDown = buttons.Contains(20) || packet.HatY > 0.5F;
            bool bDpadLeft = buttons.Contains(21) || packet.HatX < -0.5F;
            bool bDpadRight = buttons.Contains(22) || packet.HatX > 0.5F;

            HMButton pressedButtons = HMButton.None;
            if (buttons.Contains(96))
            {
                pressedButtons |= HMButton.A;
            }
            if (buttons.Contains(97))
            {
                pressedButtons |= HMButton.B;
            }
            if (buttons.Contains(99))
            {
                pressedButtons |= HMButton.X;
            }
            if (buttons.Contains(100))
            {
                pressedButtons |= HMButton.Y;
            }
            if (buttons.Contains(102))
            {
                pressedButtons |= HMButton.LeftBumper;
            }
            if (buttons.Contains(103))
            {
                pressedButtons |= HMButton.RightBumper;
            }
            if (buttons.Contains(106))
            {
                pressedButtons |= HMButton.LeftStick;
            }
            if (buttons.Contains(107))
            {
                pressedButtons |= HMButton.RightStick;
            }
            if (buttons.Contains(108))
            {
                pressedButtons |= HMButton.Start;
            }
            if (buttons.Contains(109))
            {
                pressedButtons |= HMButton.Back;
            }
            if (buttons.Contains(110))
            {
                pressedButtons |= HMButton.Guide;
            }

            HMGamepadState state = new HMGamepadState();
            state.Buttons = pressedButtons;
            state.Hat = toHat(bDpadUp, bDpadDown, bDpadLeft, bDpadRight);
            state.Axes = HMGamepadStateHelpers.StandardAxes(
                mController.Profile,
                toUnit(packet.LeftX),
                toUnit(packet.LeftY),
                toUnit(packet.RightX),
                toUnit(packet.RightY),
                toTrigger(packet.LeftTrigger, buttons.Contains(104)),
                toTrigger(packet.RightTrigger, buttons.Contains(105)));
            mController.SubmitState(state);
        }

        public void Reset()
        {
            HMGamepadState state = new HMGamepadState();
            mController.SubmitState(state);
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
                mController.Dispose();
            }
            finally
            {
                mContext.Dispose();
            }
        }

        private static HMHat toHat(bool bUp, bool bDown, bool bLeft, bool bRight)
        {
            if (bUp && bLeft)
            {
                return HMHat.NorthWest;
            }
            if (bUp && bRight)
            {
                return HMHat.NorthEast;
            }
            if (bDown && bLeft)
            {
                return HMHat.SouthWest;
            }
            if (bDown && bRight)
            {
                return HMHat.SouthEast;
            }
            if (bUp)
            {
                return HMHat.North;
            }
            if (bDown)
            {
                return HMHat.South;
            }
            if (bLeft)
            {
                return HMHat.West;
            }
            if (bRight)
            {
                return HMHat.East;
            }
            return HMHat.None;
        }

        private static float toUnit(float value)
        {
            return Math.Clamp((value + 1F) / 2F, 0F, 1F);
        }

        private static float toTrigger(float value, bool bPressed)
        {
            if (bPressed)
            {
                return 1F;
            }
            return Math.Clamp(value, 0F, 1F);
        }
    }
}
