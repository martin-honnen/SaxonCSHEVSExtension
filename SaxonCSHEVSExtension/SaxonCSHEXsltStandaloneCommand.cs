using Microsoft;
using Microsoft.VisualStudio.Extensibility;
using Microsoft.VisualStudio.Extensibility.Commands;
using Microsoft.VisualStudio.Extensibility.Shell.FileDialog;
using Saxon.Api;
using System.Diagnostics;

namespace SaxonCSHEVSExtension
{
    [VisualStudioContribution]
#pragma warning disable VSEXTPREVIEW_OUTPUTWINDOW // Type is for evaluation purposes only and is subject to change or removal in future updates.
    internal class SaxonCSHEXsltStandaloneCommand : Command
    {
        private readonly TraceSource logger;

        //private OutputChannel? outputChannel;

        private readonly Processor processor;

        private readonly SaxonCSHEOutputService outputService;


        /// <summary>
        /// Initializes a new instance of the <see cref="SaxonCSHEXsltStandaloneCommand"/> class.
        /// </summary>
        /// <param name="traceSource">Trace source instance to utilize.</param>
        public SaxonCSHEXsltStandaloneCommand(TraceSource traceSource, Processor processor, SaxonCSHEOutputService outputService)
        {
            // This optional TraceSource can be used for logging in the command. You can use dependency injection to access
            // other services here as well.
            this.logger = Requires.NotNull(traceSource, nameof(traceSource));

            this.processor = Requires.NotNull(processor, nameof(processor));

            this.outputService = Requires.NotNull(outputService, nameof(outputService));
        }

        /// <inheritdoc />
        public override CommandConfiguration CommandConfiguration => new(displayName: "%SaxonCSHEVSExtension.SaxonCSHEXsltStandaloneCommand.DisplayName%")
        {
            // Use this object initializer to set optional parameters for the command. The required parameter,
            // displayName, is set above. To localize the displayName, add an entry in .vsextension\string-resources.json
            // and reference it here by passing "%SaxonCSHEVSExtension.SaxonCSHEXsltStandaloneCommand.DisplayName%" as a constructor parameter.
            Placements = [CommandPlacement.KnownPlacements.ExtensionsMenu],
            Icon = new(ImageMoniker.KnownValues.XSLTransform, IconSettings.IconAndText),
        };

        /// <inheritdoc />
        public override async Task InitializeAsync(CancellationToken cancellationToken)
        {
            await base.InitializeAsync(cancellationToken);
        }

        /// <inheritdoc />
        public override async Task ExecuteCommandAsync(IClientContext context, CancellationToken cancellationToken)
        {
            // Get the selected item URIs from IDE context that represents the state when command was executed.
            Uri[] selectedItemPaths = [await context.GetSelectedPathAsync(cancellationToken)];

            var currentPath = selectedItemPaths.FirstOrDefault(uri => uri.IsFile && (uri.AbsoluteUri.EndsWith(".xsl") || uri.AbsoluteUri.EndsWith(".xslt") || uri.AbsoluteUri.EndsWith(".xml")));

            if (currentPath == null)
            {
                FileDialogOptions options = new()
                {
                    Title = "Select an XSLT file to run",
                    Filters = new DialogFilters([
                         new("XSLT Files", "*.xsl", "*.xslt", "*.xml")
                    ])
                    {
                        DefaultFilterIndex = 1,
                    },
                };
                string? filePath = await this.Extensibility.Shell().ShowOpenFileDialogAsync(options, cancellationToken);
                if (filePath != null)
                {
                    currentPath = new Uri(filePath);
                }
                else
                {
                    return;
                }
            }

            try
            {
                var xsltCompiler = processor.NewXsltCompiler();

                var errorList = new List<Error>();

                xsltCompiler.ErrorReporter = error => errorList.Add(error);

                try
                {
                    var xsltExecutable = xsltCompiler.Compile(currentPath);

                    var xsltTransformer = xsltExecutable.Load30();

                    errorList = new List<Error>();

                    xsltTransformer.ErrorReporter = error => errorList.Add(error);

                    try
                    {

                        string tempFilePath = Path.GetTempFileName();

                        using (var resultStream = File.OpenWrite(tempFilePath))
                        {

                            xsltTransformer.CallTemplate(null, processor.NewSerializer(resultStream));

                            resultStream.Close();
                        }

                        await this.Extensibility.Documents().OpenTextDocumentAsync(new Uri(tempFilePath), cancellationToken);

                    }
                    catch (SaxonApiException ex2)
                    {
                        await outputService.WriteOutputAsync($"Running of your XSLT failed:\r\n{ex2.Message}");
                        await outputService.WriteOutputAsync(string.Join("\r\n", errorList.Select(error => error.Message).ToList()));
                    }
                }
                catch (SaxonApiException ex)
                {
                    await outputService.WriteOutputAsync($"Compilation of your XSLT failed:\r\n{ex.Message}");
                    await outputService.WriteOutputAsync(string.Join("\r\n", errorList.Select(error => error.Message).ToList()));
                }
            }
            catch (Exception ex)
            {
                await outputService.WriteOutputAsync($"Error trying to use SaxonCS-HE:\r\n{ex.Message}");
                this.logger.TraceEvent(TraceEventType.Error, 0, $"Error trying to use SaxonCS-HE:{ex.Message}");
            }

        }

    }
}
