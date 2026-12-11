using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using EnterpriseKnowledgeAssistant.Presentation.Wpf.Behaviors;

namespace EnterpriseKnowledgeAssistant.Presentation.Tests;

public sealed class MarkdownTextBehaviorTests
{
    [Fact]
    public void RenderMarkdown_FormatsHeadingsBulletsBoldItalicAndCode()
    {
        Exception? threadException = null;
        var thread = new Thread(() =>
        {
            try
            {
                var tb = new TextBlock();
                MarkdownTextBehavior.RenderMarkdown(
                    tb,
                    "## Summary\n- **Pregnant women** are at *higher* risk.\nUse `antiviral` early.");

                var runs = tb.Inlines.OfType<Run>().ToArray();

                Assert.Contains(runs, r => r.Text == "Summary" && r.FontWeight == FontWeights.SemiBold);
                Assert.Contains(runs, r => r.Text == "Pregnant women" && r.FontWeight == FontWeights.Bold);
                Assert.Contains(runs, r => r.Text == "higher" && r.FontStyle == FontStyles.Italic);
                Assert.Contains(runs, r => r.Text.Trim() == "antiviral" && r.FontFamily.Source == "Consolas");
            }
            catch (Exception ex)
            {
                threadException = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(threadException);
    }
}
