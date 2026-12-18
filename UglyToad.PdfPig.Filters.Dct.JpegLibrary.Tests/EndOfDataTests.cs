using UglyToad.PdfPig.Tokens;

namespace UglyToad.PdfPig.Filters.Dct.JpegLibrary.Tests
{
    public class EndOfDataTests
    {
        private static readonly byte[] EndOfImage = [0xFF, 0xD9];

        public static TheoryData<string, string> Images => new()
        {
            { nameof(Baseline), Baseline },
            { nameof(BaselineRestartPerRow), BaselineRestartPerRow },
            { nameof(Progressive), Progressive },
            { nameof(ProgressiveRestartPerRow), ProgressiveRestartPerRow }
        };

        [Theory]
        [MemberData(nameof(Images))]
        public void MissingEndOfImageMarkerGivesSameImage(string name, string base64)
        {
            byte[] jpeg = Convert.FromBase64String(base64);
            Assert.Equal(EndOfImage, jpeg.Skip(jpeg.Length - 2));
            byte[] expected = Decode(jpeg);
            byte[] truncated = jpeg.Take(jpeg.Length - 2).ToArray();

            Assert.True(expected.SequenceEqual(Decode(truncated)), name);

            // Bytes between the image data and 'endstream', or half of the marker
            Assert.True(expected.SequenceEqual(Decode([.. truncated, 0x0D, 0x0A])), name);
            Assert.True(expected.SequenceEqual(Decode([.. truncated, 0xFF])), name);
        }

        /// <summary>
        /// With a restart interval of one MCU row, the last interval ends with the scan. What follows is the next
        /// scan (or the end of the image), not a restart marker.
        /// </summary>
        [Theory]
        [InlineData(Baseline, BaselineRestartPerRow)]
        [InlineData(Progressive, ProgressiveRestartPerRow)]
        public void RestartIntervalEndingWithScanGivesSameImage(string withoutRestart, string withRestart)
        {
            byte[] expected = Decode(Convert.FromBase64String(withoutRestart));

            Assert.Equal(Size * Size * 3, expected.Length);
            Assert.True(expected.SequenceEqual(Decode(Convert.FromBase64String(withRestart))));
        }

        [Fact]
        public void DataWithoutScanThrows()
        {
            byte[] jpeg = Convert.FromBase64String(Baseline);
            int startOfScan = Enumerable.Range(0, jpeg.Length - 1).First(i => jpeg[i] == 0xFF && jpeg[i + 1] == 0xDA);

            Assert.ThrowsAny<Exception>(() => Decode(jpeg.Take(2).ToArray()));
            Assert.Throws<InvalidDataException>(() => Decode(jpeg.Take(startOfScan + 4).ToArray()));
            Assert.Throws<InvalidDataException>(() => Decode([1, 2, 3, 4]));
        }

        private static byte[] Decode(byte[] jpeg)
        {
            var dictionary = new DictionaryToken(new Dictionary<NameToken, IToken>());
            return new JpegLibraryDctDecodeFilter().Decode(jpeg, dictionary, DefaultFilterProvider.Instance, 0).ToArray();
        }

        // The same 24 x 24 RGB image (4:2:0), written by cjpeg (libjpeg-turbo) with
        // -quality 50 -optimize -sample 2x2 and, as named, -progressive and -restart 1 (one restart marker per MCU row)
        private const int Size = 24;

        private const string Baseline =
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDABALDA4MChAODQ4SERATGCgaGBYWGDEjJR0oOjM9PDkzODdASFxOQERXRTc4UG1RV19iZ2hnPk1xeXBkeFxlZ2P/" +
            "2wBDARESEhgVGC8aGi9jQjhCY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2P/wAARCAAYABgDASIAAhEBAxEB/8QA" +
            "GAABAQADAAAAAAAAAAAAAAAAAAQBBQb/xAAgEAACAgICAgMAAAAAAAAAAAABAgARAwQSEyEiMTJB/8QAGAEAAwEBAAAAAAAAAAAAAAAABAUGAQP/xAAjEQAB" +
            "BAIBAwUAAAAAAAAAAAABAAIDQQQREhQhMSMyUXHw/9oADAMBAAIRAxEAPwDlMGoUYMwoCWrrdlcRdSzFh7PXjVyvFrdX5dwh0zAwtafTs3v9qlmLk+PlS4MA" +
            "RQreCIm2xafZ7fFxOPU5AGo2gtr6q0/jyBx7lZTUCLyUURK9fW7PsLqIgsx1kNjHtI8VdKExJHa2q0wFG4r4AiIiWbIlbI4BxABKo4nniF//2Q==";

        private const string BaselineRestartPerRow =
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDABALDA4MChAODQ4SERATGCgaGBYWGDEjJR0oOjM9PDkzODdASFxOQERXRTc4UG1RV19iZ2hnPk1xeXBkeFxlZ2P/" +
            "2wBDARESEhgVGC8aGi9jQjhCY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2P/wAARCAAYABgDASIAAhEBAxEB/8QA" +
            "GAABAQADAAAAAAAAAAAAAAAAAAQDBQb/xAAgEAACAgICAgMAAAAAAAAAAAABAgARAwQSEyEiMTJB/8QAGAEAAgMAAAAAAAAAAAAAAAAABAUBAwb/xAAjEQAB" +
            "BAIBAwUAAAAAAAAAAAABAAIDQQQREhQhMSMyUXHw/90ABAAC/9oADAMBAAIRAxEAPwDlMGoUYMwoCWrrdlcRdSzFh7PXjVyvFrdX5dwh0zAwtafTs3v9qlGL" +
            "k+PlS4MARQreCIm2xafZ7fFxKepyANRtBbX1Vp/HkDj3K//QzJqBF5KKIlevrdn2F1EQeY6yGxj2keKukixJHa2q0wFG4r4AiIiWbIlbI4BxABK0cTzxC//Z";

        private const string Progressive =
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDABALDA4MChAODQ4SERATGCgaGBYWGDEjJR0oOjM9PDkzODdASFxOQERXRTc4UG1RV19iZ2hnPk1xeXBkeFxlZ2P/" +
            "2wBDARESEhgVGC8aGi9jQjhCY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2P/wgARCAAYABgDASIAAhEBAxEB/8QA" +
            "GAABAQADAAAAAAAAAAAAAAAAAAMBBAX/xAAYAQACAwAAAAAAAAAAAAAAAAADBQECBP/aAAwDAQACEAMQAAAB5N7VJEm2owzUEhsMTL//xAAYEAADAQEAAAAA" +
            "AAAAAAAAAAAAARECEv/aAAgBAQABBQJZOaJCVFmCxTkzmkP/xAAYEQADAQEAAAAAAAAAAAAAAAAAAgMBIf/aAAgBAwEBPwGVBacJNou8P//EAB4RAAIBAwUA" +
            "AAAAAAAAAAAAAAECAAMRIRMyM0FC/9oACAECAQE/AS4tYbZqVPIxH5AvUeowY5n/xAAUEAEAAAAAAAAAAAAAAAAAAAAw/9oACAEBAAY/Ah//xAAZEAADAQEB" +
            "AAAAAAAAAAAAAAAAARExQRD/2gAIAQEAAT8hm6xcCajMU8GgUqo6BS4j/9oADAMBAAIAAwAAABCXx0D/xAAYEQADAQEAAAAAAAAAAAAAAAAAARExUf/aAAgB" +
            "AwEBPxDHojTJKPg//8QAGxEBAAMBAAMAAAAAAAAAAAAAAQARQTFhcfD/2gAIAQIBAT8QC08nb+rJUUDj1mxUDo5m5AgQCz//xAAbEAADAAIDAAAAAAAAAAAA" +
            "AAAAAREhUTFBYf/aAAgBAQABPxB6kRIwosFqwNGoU17TyKLkRo6SwfxCR//Z";

        private const string ProgressiveRestartPerRow =
            "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDABALDA4MChAODQ4SERATGCgaGBYWGDEjJR0oOjM9PDkzODdASFxOQERXRTc4UG1RV19iZ2hnPk1xeXBkeFxlZ2P/" +
            "2wBDARESEhgVGC8aGi9jQjhCY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2NjY2P/wgARCAAYABgDASIAAhEBAxEB/8QA" +
            "GAABAQADAAAAAAAAAAAAAAAAAAMCBAX/xAAYAQADAQEAAAAAAAAAAAAAAAADBAUBAv/dAAQAAv/aAAwDAQACEAMQAAAB5N7VJkm24of/0M6g0LBKl//EABgQ" +
            "AAMBAQAAAAAAAAAAAAAAAAABEQIS/90ABAAD/9oACAEBAAEFAlk5okf/0EqLMFin/9HkzmkP/8QAGBEAAwEBAAAAAAAAAAAAAAAAAAIDASH/3QAEAAL/2gAI" +
            "AQMBAT8BlQWnD//Qk2i7w//EAB4RAAIBAwUAAAAAAAAAAAAAAAECAAMRIRMyM0FC/9oACAECAQE/AS4tYbZqVPIxP//QfkC9R6jBjmf/xAAUEAEAAAAAAAAA" +
            "AAAAAAAAAAAQ/90ABAAD/9oACAEBAAY/An//0H//0X//xAAZEAADAQEBAAAAAAAAAAAAAAAAARExQRD/2gAIAQEAAT8hm6xcCajP/9DFPBoP/9FSqjoFLiP/" +
            "3QAEAAL/2gAMAwEAAgADAAAAEJfP/9B0D//EABgRAAMBAQAAAAAAAAAAAAAAAAABETFR/9oACAEDAQE/EMeiNM//0JKPg//EABsRAQADAQADAAAAAAAAAAAA" +
            "AAEAEUExYXHw/9oACAECAQE/EAtPJ2/qyVFA49Zs/9BUDo5m5AgQCz//xAAbEAADAAIDAAAAAAAAAAAAAAAAAREhUTFBYf/dAAQAA//aAAgBAQABPxB6kRIw" +
            "osFqwNH/0NQpr2nkU//RXIjR0lg/iEj/2Q==";
    }
}
