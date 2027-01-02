namespace StreamIO.Shared
{
    public class VideoFrameHeader
    {
        public byte Version { get; set; } = ScreenProtocol.PROTOCOL_VERSION;
        public byte Codec { get; set; }
        public ushort Flags { get; set; }
        public uint Sequence { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public long TimestampMs { get; set; }
        public int PayloadLength { get; set; }
    }
}
