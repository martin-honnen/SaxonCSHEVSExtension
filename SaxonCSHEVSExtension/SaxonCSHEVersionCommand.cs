using Microsoft;
using Microsoft.VisualStudio.Extensibility;
using Microsoft.VisualStudio.Extensibility.Commands;
using Microsoft.VisualStudio.Extensibility.Shell;
using Saxon.Api;
using System.Diagnostics;

namespace SaxonCSHEVSExtension
{
    /// <summary>
    /// SaxonCSHEVersionCommand handler.
    /// </summary>
    [VisualStudioContribution]
    internal class SaxonCSHEVersionCommand : Command
    {
        private readonly TraceSource logger;

        private readonly Processor processor;

        /// <summary>
        /// Initializes a new instance of the <see cref="SaxonCSHEVersionCommand"/> class.
        /// </summary>
        /// <param name="traceSource">Trace source instance to utilize.</param>
        public SaxonCSHEVersionCommand(TraceSource traceSource, Processor processor)
        {
            // This optional TraceSource can be used for logging in the command. You can use dependency injection to access
            // other services here as well.
            this.logger = Requires.NotNull(traceSource, nameof(traceSource));

            this.processor = Requires.NotNull(processor, nameof(processor));
        }

        /// <inheritdoc />
        public override CommandConfiguration CommandConfiguration => new("%SaxonCSHEVSExtension.SaxonCSHEVersionCommand.DisplayName%")
        {
            // Use this object initializer to set optional parameters for the command. The required parameter,
            // displayName, is set above. DisplayName is localized and references an entry in .vsextension\string-resources.json.
            Icon = new(ImageMoniker.KnownValues.Extension, IconSettings.IconAndText),
            Placements = [CommandPlacement.KnownPlacements.ExtensionsMenu]
        };

        /// <inheritdoc />
        public override Task InitializeAsync(CancellationToken cancellationToken)
        {
            // Use InitializeAsync for any one-time setup or initialization.
            return base.InitializeAsync(cancellationToken);
        }

        /// <inheritdoc />
        public override async Task ExecuteCommandAsync(IClientContext context, CancellationToken cancellationToken)
        {
            await this.Extensibility.Shell().ShowPromptAsync($"Visual Studio XSLT 3.0 extension using {processor.ProductTitle}!", PromptOptions.OK, cancellationToken);
        }
    }
}
