using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Graphics;
using System.Runtime.InteropServices;
using WarframeRelicHelper.Interfaces;

namespace WarframeRelicHelper
{
    class OcrService : IOcrService
    {
        const int SM_CXSCREEN = 0;
        const int SM_CYSCREEN = 1;
        public async Task<List<string>> RecognizeBitmapAsync(Bitmap bitmap, OcrEngine engine)
        {
            using var ms = new MemoryStream();
            bitmap.Save(ms, ImageFormat.Bmp);
            ms.Position = 0;

            using var ras = ms.AsRandomAccessStream();
            var decoder = await BitmapDecoder.CreateAsync(ras);
            using var softwareBitmap = await decoder.GetSoftwareBitmapAsync();

            double cardMergeThreshold = softwareBitmap.PixelWidth * 0.125;
            double lineStep = softwareBitmap.PixelHeight * 0.10;

            var ocrResult = await engine.RecognizeAsync(softwareBitmap);

            var allWords = ocrResult.Lines
                .SelectMany(l => l.Words)
                .OrderBy(w => w.BoundingRect.X + w.BoundingRect.Width/2.0)
                .ToList();

            var cards = new List<List<OcrWord>>();
            foreach (var word in allWords) {
                double wordCenter = word.BoundingRect.X + word.BoundingRect.Width / 2.0;
                if (cards.Count == 0)
                {
                    cards.Add(new List<OcrWord> { word });
                    continue;
                }
                var lastCard = cards[^1];
                double lastCardCenter = lastCard.Average(w => w.BoundingRect.X + w.BoundingRect.Width / 2.0);

                var abs = Math.Abs(wordCenter - lastCardCenter);
                if(abs < cardMergeThreshold)
                {
                    lastCard.Add(word);
                }
                else
                {
                    cards.Add(new List<OcrWord> { word });
                }
            }
            var result = new List<string>();
            foreach (var card in cards) {
                var orderedWords = card
                    .OrderBy(w => Math.Round(w.BoundingRect.Y / lineStep))
                    .ThenBy(w => w.BoundingRect.X)
                    .Select(w => w.Text);

                result.Add(string.Join(" ", orderedWords));
            }

            return result;
        }

        public Bitmap CaptureRewardsArea()
        {
            int screenWidth = GetSystemMetrics(SM_CXSCREEN);
            int screenHeight = GetSystemMetrics(SM_CYSCREEN);

            int cropWidth = (int)(screenHeight * 0.889);
            int cropHeight = (int)(screenHeight * 0.095);
            int cropX = (screenWidth - cropWidth) / 2;
            int cropY = (int)(screenHeight * 0.355);

            var bmp = new Bitmap(cropWidth, cropHeight);

            using var g = Graphics.FromImage(bmp);
            g.CopyFromScreen(cropX, cropY, 0, 0, bmp.Size);

            return bmp;
        }

        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int nIndex);
    }
}
