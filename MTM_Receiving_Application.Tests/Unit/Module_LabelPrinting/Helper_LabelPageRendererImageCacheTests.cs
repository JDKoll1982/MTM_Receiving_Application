using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Message;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Helper_LabelPageRendererImageCacheTests
{
    [Fact]
    public async Task Render_ShouldNotThrow_WhenPreviewsDrawTheSameLogoConcurrently()
    {
        var directory = Path.Combine(Path.GetTempPath(), "mtm-label-tests");
        Directory.CreateDirectory(directory);
        var logoPath = Path.Combine(directory, $"TEST-logo-{Guid.NewGuid():N}.png");

        try
        {
            using (var logo = new Bitmap(64, 64))
            using (var graphics = Graphics.FromImage(logo))
            {
                graphics.Clear(Color.Black);
                logo.Save(logoPath, ImageFormat.Png);
            }

            var layout = Label_MessageTemplate.Create(
                new Model_MessageLabelContent(
                    "TEST-MESSAGE",
                    string.Empty,
                    "Attention",
                    string.Empty,
                    string.Empty,
                    false,
                    string.Empty,
                    1,
                    1
                ),
                logoPath
            );
            var start = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            var renders = Enumerable
                .Range(0, 8)
                .Select(_ =>
                    Task.Run(async () =>
                    {
                        await start.Task;
                        for (var index = 0; index < 12; index++)
                        {
                            using var preview = Helper_LabelPageRenderer.Render(layout, 120f);
                        }
                    })
                )
                .ToArray();

            start.SetResult(true);

            await FluentActions
                .Awaiting(() => Task.WhenAll(renders))
                .Should()
                .NotThrowAsync();
        }
        finally
        {
            File.Delete(logoPath);
        }
    }
}
