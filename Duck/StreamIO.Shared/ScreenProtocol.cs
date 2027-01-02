using System.Buffers.Binary;

namespace StreamIO.Shared
{
    public static class ScreenProtocol
    {
        public const byte PROTOCOL_VERSION = 1;
        public const int HEADER_SIZE = 32;
        public const int MAX_PAYLOAD_SIZE = 8 * 1024 * 1024;
        public const uint MAGIC = 0x564F4953; // "SIOV"
        public const byte CODEC_JPEG = 1;
        public const byte CODEC_H264 = 2;
        public const ushort FLAG_KEYFRAME = 1;

        public static void WriteHeader(Span<byte> buffer, VideoFrameHeader header)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }
            if (buffer.Length < HEADER_SIZE)
            {
                throw new ArgumentException("화면 프레임 헤더 버퍼가 너무 작습니다.", nameof(buffer));
            }

            BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(0, 4), MAGIC);
            buffer[4] = header.Version;
            buffer[5] = header.Codec;
            BinaryPrimitives.WriteUInt16LittleEndian(buffer.Slice(6, 2), header.Flags);
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(8, 4), header.Sequence);
            BinaryPrimitives.WriteInt32LittleEndian(buffer.Slice(12, 4), header.Width);
            BinaryPrimitives.WriteInt32LittleEndian(buffer.Slice(16, 4), header.Height);
            BinaryPrimitives.WriteInt64LittleEndian(buffer.Slice(20, 8), header.TimestampMs);
            BinaryPrimitives.WriteInt32LittleEndian(buffer.Slice(28, 4), header.PayloadLength);
        }

        public static bool TryReadHeader(ReadOnlySpan<byte> buffer, out VideoFrameHeader? headerOrNull)
        {
            headerOrNull = null;
            if (buffer.Length < HEADER_SIZE)
            {
                return false;
            }

            uint magic = BinaryPrimitives.ReadUInt32LittleEndian(buffer.Slice(0, 4));
            if (magic != MAGIC)
            {
                return false;
            }

            byte version = buffer[4];
            if (version != PROTOCOL_VERSION)
            {
                return false;
            }

            int width = BinaryPrimitives.ReadInt32LittleEndian(buffer.Slice(12, 4));
            int height = BinaryPrimitives.ReadInt32LittleEndian(buffer.Slice(16, 4));
            int payloadLength = BinaryPrimitives.ReadInt32LittleEndian(buffer.Slice(28, 4));
            if (width <= 0 || height <= 0 || payloadLength < 0 || payloadLength > MAX_PAYLOAD_SIZE)
            {
                return false;
            }

            VideoFrameHeader header = new VideoFrameHeader();
            header.Version = version;
            header.Codec = buffer[5];
            header.Flags = BinaryPrimitives.ReadUInt16LittleEndian(buffer.Slice(6, 2));
            header.Sequence = BinaryPrimitives.ReadUInt32LittleEndian(buffer.Slice(8, 4));
            header.Width = width;
            header.Height = height;
            header.TimestampMs = BinaryPrimitives.ReadInt64LittleEndian(buffer.Slice(20, 8));
            header.PayloadLength = payloadLength;
            headerOrNull = header;
            return true;
        }
    }
}
