namespace StreamIO.Shared
{
    public class ControllerPacket
    {
        public int Version { get; set; } = 1;
        public int[] Buttons { get; set; } = Array.Empty<int>(); // 같은 형태의 버튼 정수 값들을 하나의 배열로 관리
        public float LeftX { get; set; }
        public float LeftY { get; set; }
        public float RightX { get; set; }
        public float RightY { get; set; }
        public float LeftTrigger { get; set; }
        public float RightTrigger { get; set; }
        public float HatX { get; set; }
        public float HatY { get; set; }
    }
}
