using Microsoft;
using Microsoft.VisualStudio.Extensibility;
using Microsoft.VisualStudio.Extensibility.Documents;
using Microsoft.VisualStudio.Extensibility.Helpers;


namespace SaxonCSHEVSExtension
{
#pragma warning disable VSEXTPREVIEW_OUTPUTWINDOW // Type is for evaluation purposes only and is subject to change or removal in future updates.

    internal class SaxonCSHEOutputService : DisposableObject
    {
#pragma warning disable CA2213 // Disposable fields should be disposed, object now owned by this instance.
        private readonly VisualStudioExtensibility extensibility;
#pragma warning restore CA2213 // Disposable fields should be disposed
        //private readonly Dictionary<Uri, CancellationTokenSource> documentCancellationTokens;
        private readonly Task initializationTask;
        private OutputChannel? outputChannel;

        public SaxonCSHEOutputService(VisualStudioExtensibility extensibility)
        {
            this.extensibility = Requires.NotNull(extensibility, nameof(extensibility));
            this.initializationTask = Task.Run(this.InitializeAsync);
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (isDisposing)
            {
                this.outputChannel?.Dispose();
            }
        }

        private async Task InitializeAsync()
        {
            this.outputChannel = await this.extensibility.Views().Output.CreateOutputChannelAsync("SaxonCS-HE output view", default);
        }

        public async Task WriteOutputAsync(string message)
        {
            if (this.outputChannel == null)
            {
                // Wait for initialization to complete
                await InitializeAsync();
            }
            if (this.outputChannel != null)
            {
                await this.outputChannel.WriteLineAsync(message);
            }
        }
    }
}
#pragma warning restore VSEXTPREVIEW_OUTPUTWINDOW // Type is for evaluation purposes only and is subject to change or removal in future updates.
