using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Media.Ocr;

namespace WarframeRelicHelper.Interfaces
{
    public interface IOcrService
    {
        Task<List<string>> RecognizeBitmapAsync(Bitmap bitmap, OcrEngine engine);

        Bitmap CaptureRewardsArea();
    }
}
