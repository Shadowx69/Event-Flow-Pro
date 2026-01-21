using QRCoder;

namespace EventFlowPro.Api.Services
{
    public interface IQrService
    {
        byte[] GeneratePng(string content, int pixelsPerModule = 10);
        string GenerateSvg(string content, int pixelsPerModule = 10);
    }

    public class QrService : IQrService
    {
        public byte[] GeneratePng(string content, int pixelsPerModule = 10)
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
            var pngQr = new PngByteQRCode(data);
            return pngQr.GetGraphic(pixelsPerModule);
        }

        public string GenerateSvg(string content, int pixelsPerModule = 10)
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
            var svgQrCode = new SvgQRCode(data);
            return svgQrCode.GetGraphic(pixelsPerModule);
        }
    }
}