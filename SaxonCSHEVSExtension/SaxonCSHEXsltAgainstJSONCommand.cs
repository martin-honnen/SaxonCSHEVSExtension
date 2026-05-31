using Microsoft;
using Microsoft.VisualStudio.Extensibility;
using Microsoft.VisualStudio.Extensibility.Commands;
using Microsoft.VisualStudio.Extensibility.Shell.FileDialog;
using Saxon.Api;
using System.Diagnostics;

namespace SaxonCSHEVSExtension
{
    /// <summary>
    /// SaxonCSHEXsltAgainstJSONCommand handler.
    /// </summary>
    [VisualStudioContribution]
    internal class SaxonCSHEXsltAgainstJSONCommand : Command
    {
        private readonly TraceSource logger;

        private readonly Processor processor;

        private readonly SaxonCSHEOutputService outputService;

        /// <summary>
        /// Initializes a new instance of the <see cref="SaxonCSHEXsltAgainstJSONCommand"/> class.
        /// </summary>
        /// <param name="traceSource">Trace source instance to utilize.</param>
        public SaxonCSHEXsltAgainstJSONCommand(TraceSource traceSource, Processor processor, SaxonCSHEOutputService outputService)
        {
            // This optional TraceSource can be used for logging in the command. You can use dependency injection to access
            // other services here as well.
            this.logger = Requires.NotNull(traceSource, nameof(traceSource));

            this.processor = Requires.NotNull(processor, nameof(processor));

            this.outputService = Requires.NotNull(outputService, nameof(SaxonCSHEOutputService));

        }

        /// <inheritdoc />
        public override CommandConfiguration CommandConfiguration => new(displayName: "%SaxonCSHEVSExtension.SaxonCSHEXsltAgainstJSONCommand.DisplayName%")
        {
            // Use this object initializer to set optional parameters for the command. The required parameter,
            // displayName, is set above. To localize the displayName, add an entry in .vsextension\string-resources.json
            // and reference it here by passing "%SaxonCSHEVSExtension.SaxonCSHEXsltAgainstJSONCommand.DisplayName%" as a constructor parameter.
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
                    Title = "Select XSLT file",
                    Filters = new DialogFilters([
                         new("XSLT Files", "*.xsl", "*.xslt", "*.xml")
                    ])
                    {
                        DefaultFilterIndex = 0,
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

                    FileDialogOptions options = new()
                    {
                        Title = "Select JSON input file",
                        Filters = new DialogFilters([
                             new("JSON Files", "*.json", "*.js")
                        ])
                        {
                            DefaultFilterIndex = 0,
                        },
                    };

                    string? jsonFilePath = await this.Extensibility.Shell().ShowOpenFileDialogAsync(options, cancellationToken);

                    if (jsonFilePath == null)
                    {
                        await outputService.WriteOutputAsync("No JSON input file selected!");    //await outputChannel.WriteLineAsync("No XML input file selected!");

                        return;
                    }

                    errorList = new List<Error>();

                    xsltTransformer.ErrorReporter = error => errorList.Add(error);

                    var jsonBuilder = processor.NewJsonBuilder();

                    try
                    {
                        var xdmValue = jsonBuilder.ParseJson(File.OpenText(jsonFilePath));

                        xsltTransformer.GlobalContextItem = xdmValue[0];

                        string tempFilePath = Path.GetTempFileName();


                        using (var resultStream = File.OpenWrite(tempFilePath))
                        {

                            try
                            {
                                xsltTransformer.ApplyTemplates(xdmValue, processor.NewSerializer(resultStream));

                                resultStream.Close();

                                await this.Extensibility.Documents().OpenTextDocumentAsync(new Uri(tempFilePath), cancellationToken);

                            }
                            catch (SaxonApiException ex)
                            {
                                await outputService.WriteOutputAsync($"Running XSLT on your JSON failed:\r\n{ex.Message}");
                                await outputService.WriteOutputAsync(string.Join("\r\n", errorList.Select(error => error.Message).ToList()));
                                return;
                            }
                        }

                    }
                    catch (SaxonApiException ex)
                    {
                        await outputService.WriteOutputAsync($"Parsing of your JSON input file failed:\r\n{ex.Message}");
                        return;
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
